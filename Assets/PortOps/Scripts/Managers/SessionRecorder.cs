using System;
using System.Collections.Generic;
using PortOps.Assessment;
using PortOps.Controllers;
using PortOps.Data;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Managers
{
    /// <summary>Captures semantic events + sampled telemetry (~10 Hz). Never scores in real time.</summary>
    public sealed class SessionRecorder : MonoBehaviour, IAssessmentEventSink
    {
        [SerializeField] private float sampleHz = 10f;
        [SerializeField] private ScoringProfile scoring;

        private SessionData data;
        private CraneController crane;
        private float startTime, nextSample, idleTime;

        public bool Recording { get; private set; }
        public SessionData Data => data;

        private void Awake() => ServiceLocator.Current.Register(this);

        private void OnEnable() => Observers.Get<SimulationEvent>(ObserverNameConstants.OnSimulationEvent)?.Bind(this, Record);
        private void OnDisable() => Observers.Get<SimulationEvent>(ObserverNameConstants.OnSimulationEvent)?.Unbind(Record);

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<SessionRecorder>())
                ServiceLocator.Current.Unregister<SessionRecorder>();
        }

        public void Begin(SessionContext ctx, ScenarioDefinition scenario, CraneController craneController)
        {
            crane = craneController;
            startTime = Time.time;
            idleTime = 0f;
            data = new SessionData
            {
                sessionId = Guid.NewGuid().ToString(),
                startUtc = DateTime.UtcNow.ToString("o"),
                mode = ctx.Mode.ToString(),
                assistanceLevel = ctx.Assistance.ToString(),
                operatorId = ctx.OperatorId,
                craneProfileId = crane.Definition.profileId,
                scenarioId = scenario.scenarioId,
                scenarioVersion = scenario.scenarioVersion,
                scoringProfileVersion = scoring ? scoring.version : 0,
                referenceDurationSeconds = scenario.referenceDurationSeconds,
                buildVersion = Application.version
            };
            Recording = true;
            Record(new SimulationEvent(SimEventTypes.SessionStarted, EventSeverity.Info, $"Session started: {scenario.scenarioId} / {ctx.Mode}"));
        }

        public void Record(SimulationEvent e)
        {
            if (!Recording || e == null) return;
            e.elapsedSeconds = Time.time - startTime;
            data.events.Add(e);
        }

        public void Finish(bool abandoned, int jobsCompleted, int jobsRequired)
        {
            if (!Recording) return;
            Record(new SimulationEvent(abandoned ? SimEventTypes.SessionAbandoned : SimEventTypes.SessionEnded, abandoned ? EventSeverity.Major : EventSeverity.Info,
                abandoned ? "Session exited before completion" : "Session completed"));
            Recording = false;
            data.abandoned = abandoned;
            data.jobsCompleted = jobsCompleted;
            data.jobsRequired = jobsRequired;
            data.durationSeconds = Time.time - startTime;
            data.idleSeconds = idleTime;

            var report = ReportBuilder.Build(data, PerformanceEvaluator.Evaluate(data, scoring));
            if (ServiceLocator.Current.IsExist(out ReportRepository repo)) repo.Save(report);
            Observers.Get<SessionReport>(ObserverNameConstants.OnReportReady)?.Notify(report);
        }

        private void FixedUpdate()
        {
            if (!Recording || !crane) return;
            bool moving = Mathf.Abs(crane.Hoist.Velocity) + Mathf.Abs(crane.Trolley.Velocity) + Mathf.Abs(crane.Gantry.Velocity) > 0.01f;
            if (!moving) idleTime += Time.fixedDeltaTime;
            if (Time.time < nextSample) return;
            nextSample = Time.time + 1f / Mathf.Max(1f, sampleHz);
            data.samples.Add(new TelemetrySample
            {
                t = Time.time - startTime,
                hoist = crane.Hoist.Position,
                trolley = crane.Trolley.Position,
                gantry = crane.Gantry.Position,
                trolleySpeed = crane.Trolley.Velocity,
                hoistSpeed = crane.Hoist.Velocity,
                swayDeg = crane.Sway.SwayDegrees,
                loaded = crane.Spreader.Carried != null
            });
        }
    }

    [Serializable]
    public sealed class TelemetrySample
    {
        public float t, hoist, trolley, gantry, trolleySpeed, hoistSpeed, swayDeg;
        public bool loaded;
    }

    /// <summary>Immutable-after-Finish raw session. Schema-versioned.</summary>
    [Serializable]
    public sealed class SessionData
    {
        public int schemaVersion = 1;
        public string sessionId, startUtc, mode, assistanceLevel, operatorId, craneProfileId, scenarioId, buildVersion;
        public int scenarioVersion, scoringProfileVersion, jobsCompleted, jobsRequired;
        public float durationSeconds, idleSeconds, referenceDurationSeconds;
        public bool abandoned;
        public List<SimulationEvent> events = new List<SimulationEvent>();
        public List<TelemetrySample> samples = new List<TelemetrySample>();
    }
}
