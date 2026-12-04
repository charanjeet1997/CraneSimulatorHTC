using System;
using PortOps.Assessment;
using PortOps.Cargo;
using PortOps.Data;
using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>
    /// Spreader pickup state machine: Free -> Aligned -> Contact -> Locking -> Locked -> Loaded -> SetDown -> Unlocking -> Free.
    /// Owns alignment, lock/unlock and carry. Does not advance the scenario (JobController listens to StateChanged).
    /// Transform pivot = spreader underside centre, forward = container length axis.
    /// </summary>
    public sealed class SpreaderController : MonoBehaviour
    {
        [SerializeField] private CraneDefinition definition;
        [SerializeField] private Vector3 detectHalfExtents = new Vector3(1.6f, 0.6f, 6.5f);
        [SerializeField] private LayerMask cargoMask = ~0;

        private readonly Collider[] hits = new Collider[8];
        private float lockProgress; // 0..1
        private PlacementValidator validator;

        public event Action<SpreaderState> StateChanged;
        public event Action<int> CornersChanged;

        public SpreaderState State { get; private set; } = SpreaderState.Free;
        public ContainerCargo Candidate { get; private set; }  // container under spreader (not carried)
        public ContainerCargo Carried { get; private set; }
        public int LockedCorners { get; private set; }
        public float HorizontalOffset { get; private set; } = float.PositiveInfinity;
        public float YawError { get; private set; }
        public float VerticalGap { get; private set; } = float.PositiveInfinity;

        /// <summary>Spreader is resting on something: rope must not pay out further.</summary>
        public bool IsGrounded => State is SpreaderState.Contact or SpreaderState.Locking or SpreaderState.Locked or SpreaderState.SetDown or SpreaderState.Unlocking;

        public bool IsAligned => Candidate && HorizontalOffset <= definition.alignTolerance && YawError <= definition.alignYawTolerance;

        public void Configure(CraneDefinition craneDefinition) => definition = craneDefinition;

        private void Start() => ServiceLocatorFramework.ServiceLocator.Current?.IsExist(out validator);

        public void Tick(float dt)
        {
            if (!validator) ServiceLocatorFramework.ServiceLocator.Current?.IsExist(out validator);
            switch (State)
            {
                case SpreaderState.Free:
                case SpreaderState.Aligned:
                case SpreaderState.Contact:
                    Sense();
                    if (Candidate && IsAligned && VerticalGap <= definition.contactTolerance) Set(SpreaderState.Contact);
                    else if (Candidate && IsAligned) Set(SpreaderState.Aligned);
                    else Set(SpreaderState.Free);
                    break;

                case SpreaderState.Locking:
                    lockProgress += dt / Mathf.Max(0.01f, definition.lockDuration);
                    SetCorners(Mathf.Clamp(Mathf.FloorToInt(lockProgress * 4f + 0.001f), 0, 4));
                    if (lockProgress >= 1f)
                    {
                        Carried = Candidate;
                        Carried.AttachTo(transform);
                        Set(SpreaderState.Locked);
                        SimEvents.Raise(SimEventTypes.LockEngaged, EventSeverity.Info, "Twistlocks engaged 4/4");
                    }
                    break;

                case SpreaderState.Locked:
                    if (!Supported()) Set(SpreaderState.Loaded);
                    break;

                case SpreaderState.Loaded:
                    if (Supported()) Set(SpreaderState.SetDown);
                    break;

                case SpreaderState.SetDown:
                    if (!Supported()) Set(SpreaderState.Loaded);
                    break;

                case SpreaderState.Unlocking:
                    lockProgress -= dt / Mathf.Max(0.01f, definition.unlockDuration);
                    SetCorners(Mathf.Clamp(Mathf.CeilToInt(lockProgress * 4f - 0.001f), 0, 4));
                    if (lockProgress <= 0f)
                    {
                        var released = Carried;
                        ContainerSlot slot = validator ? validator.SlotUnder(released) : null;
                        released.Release(slot);
                        Carried = null;
                        Candidate = released;

                        // Mid-air drop physics & catastrophic impact handler
                        if (slot == null && !Supported())
                        {
                            released.transform.SetParent(null, true);
                            var rb = released.GetComponent<Rigidbody>() ?? released.gameObject.AddComponent<Rigidbody>();
                            rb.isKinematic = false;
                            rb.useGravity = true;
                            rb.mass = released.MassTonnes * 1000f;
                            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                            if (!released.GetComponent<ContainerImpactHandler>())
                                released.gameObject.AddComponent<ContainerImpactHandler>();
                        }

                        SimEvents.Raise(SimEventTypes.UnlockEngaged, EventSeverity.Info, "Twistlocks released");
                        Set(SpreaderState.Free);
                        Released?.Invoke(released);
                    }
                    break;
            }
        }

        public event Action<ContainerCargo> Released;

        /// <summary>Caller must pass the interlock first.</summary>
        public void BeginLock()
        {
            if (State != SpreaderState.Contact) return;
            lockProgress = 0f;
            Set(SpreaderState.Locking);
        }

        /// <summary>Caller must pass the interlock first.</summary>
        public void BeginUnlock()
        {
            if (State != SpreaderState.SetDown && State != SpreaderState.Locked && State != SpreaderState.Loaded) return;
            lockProgress = 1f;
            Set(SpreaderState.Unlocking);
        }

        private bool Supported() => Carried && validator && validator.IsSupported(Carried);

        private void Sense()
        {
            Candidate = null;
            HorizontalOffset = VerticalGap = float.PositiveInfinity;
            YawError = 0f;
            Vector3 centre = transform.position - Vector3.up * detectHalfExtents.y;
            int n = Physics.OverlapBoxNonAlloc(centre, detectHalfExtents, hits, transform.rotation, cargoMask, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].GetComponentInParent<ContainerCargo>();
                if (!c || c.IsCarried) continue;
                Vector3 top = c.TopCenter;
                float h = Vector2.Distance(new Vector2(top.x, top.z), new Vector2(transform.position.x, transform.position.z));
                if (h >= best) continue;
                best = h;
                Candidate = c;
                HorizontalOffset = h;
                VerticalGap = transform.position.y - top.y;
                float yaw = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, c.transform.eulerAngles.y));
                YawError = yaw > 90f ? 180f - yaw : yaw;
            }
        }

        private void SetCorners(int corners)
        {
            if (corners == LockedCorners) return;
            LockedCorners = corners;
            CornersChanged?.Invoke(corners);
            Observers.Get<int>(ObserverNameConstants.OnTwistlocksChanged)?.Notify(corners);
        }

        private void Set(SpreaderState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(next);
            Observers.Get<SpreaderState>(ObserverNameConstants.OnSpreaderStateChanged)?.Notify(next);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = Matrix4x4.TRS(transform.position - Vector3.up * detectHalfExtents.y, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, detectHalfExtents * 2f);
        }
    }
}
