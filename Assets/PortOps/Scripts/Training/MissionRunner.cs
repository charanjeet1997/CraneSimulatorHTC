using System.Collections.Generic;
using FlowSystem;
using PortOps.Controllers;
using PortOps.Managers;
using UnityEngine;

namespace PortOps.Training
{
    /// <summary>Snapshot sent to presenters whenever the active step changes.</summary>
    public sealed class MissionStepState
    {
        public MissionDefinition Mission;
        public MissionStepDefinition Step;   // null when the mission for this job is finished
        public int Index, Count;
        public JobController Job;
        public string Format(string s) => Job == null || string.IsNullOrEmpty(s) ? s :
            s.Replace("{container}", Job.Definition.containerId).Replace("{source}", Job.Definition.sourceSlotId).Replace("{target}", Job.Definition.targetSlotId);
    }

    /// <summary>
    /// Plays a MissionDefinition as a linear ExternalFramework Flow, one job at a time.
    /// Picks the asset matching the current scenario + mode. Knows nothing about UI; presenters listen on Observers.
    /// </summary>
    public sealed class MissionRunner : MonoBehaviour
    {
        [SerializeField] private CraneController crane;
        [SerializeField] private ScenarioRunner scenario;
        [SerializeField] private MissionDefinition[] library;

        private readonly MissionContext ctx = new MissionContext();
        private readonly List<MissionStepNode> nodes = new List<MissionStepNode>();
        private Flow flow;
        private int index;
        private MissionDefinition mission;
        private JobController builtFor;
        private bool sessionStepsDone;
        private SessionFlowController _flowController;

        public MissionDefinition Mission => mission;
        public MissionStepState Current { get; private set; }

        public void Configure(CraneController c, ScenarioRunner s, MissionDefinition[] missions) { crane = c; scenario = s; library = missions; }

        private void Awake() => ServiceLocatorFramework.ServiceLocator.Current.Register(this);
        private void OnDestroy()
        {
            if (ServiceLocatorFramework.ServiceLocator.Current != null && ServiceLocatorFramework.ServiceLocator.Current.Has<MissionRunner>())
                ServiceLocatorFramework.ServiceLocator.Current.Unregister<MissionRunner>();
        }

        /// <summary>ACK console button / Enter key.</summary>
        public void Ack() => ctx.AckPressed = true;

        private void Update()
        {
            if (!crane || !scenario) return;
            if (_flowController == null) ServiceLocatorFramework.ServiceLocator.Current.IsExist(out _flowController);
            if (_flowController && _flowController.Paused) return; // the step waits
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame) Ack();

            var job = scenario.CurrentJob;
            if (job != builtFor) { BuildFor(job); builtFor = job; }
            if (flow == null || index >= nodes.Count) return;

            // linear: only the active node is validated; satisfied steps advance one per frame
            if (nodes[index].ValidateFlow())
            {
                if (nodes[index].Def.oncePerSession && index == LastSessionStep()) sessionStepsDone = true;
                flow.MoveNext();
                index++;
                Publish();
                if (index >= nodes.Count) Observers.Get<MissionRunner>(ObserverNameConstants.OnMissionCompleted)?.Notify(this);
            }
            ctx.AckPressed = false;
        }

        private int LastSessionStep()
        {
            int last = -1; for (int i = 0; i < nodes.Count; i++) if (nodes[i].Def.oncePerSession) last = i; return last;
        }

        private void BuildFor(JobController job)
        {
            nodes.Clear(); index = 0; flow = null;
            ctx.Crane = crane; ctx.Job = job; ctx.LockRope = -1f; ctx.AckPressed = false;
            mission = Pick();
            if (mission != null && job != null)
            {
                foreach (var s in mission.steps)
                    if (!s.oncePerSession || !sessionStepsDone) nodes.Add(new MissionStepNode(s, nodes.Count, ctx));
                flow = new Flow(new List<FlowNode>(nodes));
                flow.Start();
            }
            Publish();
        }

        private MissionDefinition Pick()
        {
            var c = SessionContext.Current;
            if (library == null) return null;
            foreach (var m in library) if (m && m.mode == c.Mode && m.scenarioId == scenario.Scenario.scenarioId) return m;
            foreach (var m in library) if (m && m.mode == c.Mode && string.IsNullOrEmpty(m.scenarioId)) return m; // generic per mode
            return null;
        }

        private void Publish()
        {
            Current = new MissionStepState
            {
                Mission = mission, Job = ctx.Job, Index = index, Count = nodes.Count,
                Step = index < nodes.Count ? nodes[index].Def : null
            };
            Observers.Get<MissionStepState>(ObserverNameConstants.OnMissionStep)?.Notify(Current);
        }
    }
}
