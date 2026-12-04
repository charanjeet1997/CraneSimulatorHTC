using System.Collections.Generic;
using PortOps.Cargo;
using PortOps.Data;
using PortOps.Managers;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Controllers
{
    /// <summary>Loads a handcrafted scenario, runs its job sequence, ends the session. Started by PortWorld.Initialize. No XR input here.</summary>
    public sealed class ScenarioRunner : MonoBehaviour
    {
        [SerializeField] private ScenarioDefinition scenario;
        [SerializeField] private ScenarioDefinition[] alternatives; // picked by SessionContext.ScenarioId
        [SerializeField] private CraneController crane;
        [SerializeField] private PlacementValidator validator;

        private readonly List<JobController> jobs = new List<JobController>();
        private SessionRecorder recorder;

        public ScenarioDefinition Scenario => scenario;
        public JobController CurrentJob => CurrentIndex >= 0 && CurrentIndex < jobs.Count ? jobs[CurrentIndex] : null;
        public int CurrentIndex { get; private set; } = -1;
        public int JobCount => jobs.Count;
        public int Completed { get; private set; }
        public bool Running { get; private set; }

        public void Configure(ScenarioDefinition s, ScenarioDefinition[] alts, CraneController c, PlacementValidator v)
        {
            scenario = s; alternatives = alts; crane = c; validator = v;
        }

        public void Retry() => SceneFlow.Restart();
        public void ExitToLobby() => SceneFlow.LoadLobby();

        private void Awake() => ServiceLocator.Current.Register(this);

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<ScenarioRunner>())
                ServiceLocator.Current.Unregister<ScenarioRunner>();
        }

        public void Begin()
        {
            var ctx = SessionContext.Current;
            if (alternatives != null)
                foreach (var a in alternatives)
                    if (a && a.scenarioId == ctx.ScenarioId && System.Array.IndexOf(a.allowedModes, ctx.Mode) >= 0) scenario = a;
            if (System.Array.IndexOf(scenario.allowedModes, ctx.Mode) < 0) ctx.Mode = scenario.allowedModes[0];

            ServiceLocator.Current.IsExist(out recorder);
            foreach (var slot in GetComponentsInChildren<ContainerSlot>(true)) validator.RegisterSlot(slot);
            foreach (var c in GetComponentsInChildren<ContainerCargo>(true))
            {
                var s = validator.SlotUnder(c, 0.5f);
                if (s && Mathf.Abs(c.BottomY - s.SurfaceCenter.y) < 0.1f) c.PlaceIn(s);
            }

            jobs.Clear();
            for (int i = 0; i < scenario.jobs.Length; i++)
            {
                var def = scenario.jobs[i];
                jobs.Add(new JobController(i, def, FindContainer(def.containerId), FindSlot(def.targetSlotId), crane.Spreader, validator));
            }
            CurrentIndex = -1;
            Completed = 0;
            Running = true;
            crane.Operating = true;
            crane.Sway.AntiSwayAssist = ctx.Mode == SessionMode.Assessment ? 0f : (ctx.Mode == SessionMode.Explore ? 0.6f : 0.2f);
            recorder?.Begin(ctx, scenario, crane);
            Next();
        }

        /// <summary>Exit before completion. Assessment records Abandoned, never a valid result.</summary>
        public void Abandon()
        {
            if (!Running) return;
            CurrentJob?.End();
            Running = false;
            crane.Operating = false;
            recorder?.Finish(true, Completed, jobs.Count);
        }

        public void Fail(string reason)
        {
            if (!Running) return;
            CurrentJob?.End();
            Running = false;
            crane.Operating = false;
            recorder?.Finish(false, Completed, jobs.Count);
            Observers.Get<ScenarioRunner>(ObserverNameConstants.OnScenarioCompleted)?.Notify(this);
        }

        private void Update()
        {
            if (Running && CurrentJob != null)
            {
                CurrentJob.Tick(Time.deltaTime);
            }
        }

        private void Next()
        {
            CurrentJob?.End();
            CurrentIndex++;
            if (CurrentIndex >= jobs.Count) { Finish(); return; }
            CurrentJob.Changed += OnJobChanged;
            CurrentJob.Begin();
        }

        private void OnJobChanged(JobController job)
        {
            if (job.State != JobState.Completed) return;
            job.Changed -= OnJobChanged;
            Completed++;
            Next();
        }

        private void Finish()
        {
            Running = false;
            crane.Operating = false;
            recorder?.Finish(false, Completed, jobs.Count);
            Observers.Get<ScenarioRunner>(ObserverNameConstants.OnScenarioCompleted)?.Notify(this);
        }

        private ContainerCargo FindContainer(string id)
        {
            foreach (var c in GetComponentsInChildren<ContainerCargo>(true)) if (c.ContainerId == id) return c;
            Debug.LogError($"[PortOps] Container {id} not in world");
            return null;
        }

        private ContainerSlot FindSlot(string id)
        {
            foreach (var s in GetComponentsInChildren<ContainerSlot>(true)) if (s.SlotId == id) return s;
            Debug.LogError($"[PortOps] Slot {id} not in world");
            return null;
        }
    }
}
