using System;
using PortOps.Assessment;
using PortOps.Cargo;
using PortOps.Crane;
using PortOps.Data;
using UnityEngine;

namespace PortOps.Controllers
{
    /// <summary>Advances one pickup/drop-off: Assigned -> InProgress -> PickedUp -> InTransit -> SetDown -> Completed.</summary>
    public sealed class JobController
    {
        private readonly SpreaderController spreader;
        private readonly PlacementValidator validator;

        public JobDefinition Definition { get; }
        public ContainerCargo Container { get; }
        public ContainerSlot Target { get; }
        public JobState State { get; private set; } = JobState.Assigned;
        public float StartTime { get; private set; }
        public float Duration { get; private set; }
        public PlacementResult Placement { get; private set; }
        public int Index { get; }

        private bool awaitingClearance;
        private bool departing;
        private float departureTimer;
        private const float DepartureDelay = 3.5f;

        public event Action<JobController> Changed;

        public JobController(int index, JobDefinition def, ContainerCargo container, ContainerSlot target, SpreaderController spreader, PlacementValidator validator)
        {
            Index = index; Definition = def; Container = container; Target = target;
            this.spreader = spreader; this.validator = validator;
        }

        public void Begin()
        {
            StartTime = Time.time;
            SimEvents.CurrentJobId = Definition.jobId;
            spreader.StateChanged += OnSpreader;
            spreader.Released += OnReleased;
            Set(JobState.InProgress);
            SimEvents.Raise(SimEventTypes.JobStarted, EventSeverity.Info, $"Job {Definition.jobId} started: {Definition.containerId} to {Definition.targetSlotId}");
        }

        public void End()
        {
            awaitingClearance = false;
            departing = false;
            spreader.StateChanged -= OnSpreader;
            spreader.Released -= OnReleased;
        }

        public void Tick(float dt)
        {
            if (awaitingClearance && Container != null)
            {
                float clearance = 2.5f;
                if (spreader.Carried == null && spreader.transform.position.y >= Container.TopY + clearance)
                {
                    awaitingClearance = false;
                    departing = true;
                    departureTimer = DepartureDelay;

                    if (ServiceLocatorFramework.ServiceLocator.Current != null &&
                        ServiceLocatorFramework.ServiceLocator.Current.IsExist(out PortOps.Managers.TruckManager trucks))
                    {
                        trucks.Depart(Definition.targetSlotId, Target != null ? Target.SurfaceCenter : Vector3.zero, Container);
                    }
                }
            }
            else if (departing)
            {
                departureTimer -= dt;
                if (departureTimer <= 0f)
                {
                    departing = false;
                    SimEvents.Raise(SimEventTypes.JobCompleted, EventSeverity.Info, $"Job {Definition.jobId} completed", Duration);
                    Set(JobState.Completed);
                }
            }
        }

        private void OnSpreader(SpreaderState s)
        {
            if (spreader.Carried != Container) return;
            if (s == SpreaderState.Loaded) Set(State == JobState.InProgress ? JobState.PickedUp : JobState.InTransit);
            else if (s == SpreaderState.SetDown) Set(JobState.SetDown);
        }

        private void OnReleased(ContainerCargo released)
        {
            if (released != Container) return;
            Placement = validator.Evaluate(Container, Target);
            if (Placement.Valid)
            {
                Duration = Time.time - StartTime;
                bool good = Placement.DeviationMeters <= 0.10f;
                SimEvents.Raise(SimEventTypes.Placement, good ? EventSeverity.Good : EventSeverity.Info,
                    good ? "Stable placement within accuracy target" : "Placement accepted", Placement.DeviationMeters);
                awaitingClearance = true;
                Set(JobState.SetDown);
            }
            else
            {
                SimEvents.Raise(SimEventTypes.Placement, EventSeverity.Minor, Placement.FailReason, Placement.DeviationMeters);
                Set(JobState.InProgress); // container must be picked up again
            }
        }

        private void Set(JobState s)
        {
            if (s == JobState.PickedUp) { State = s; Changed?.Invoke(this); s = JobState.InTransit; }
            State = s;
            Changed?.Invoke(this);
            Observers.Get<JobController>(ObserverNameConstants.OnJobStateChanged)?.Notify(this);
        }
    }
}
