using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Cargo
{
    public readonly struct PlacementResult
    {
        public readonly bool Valid;
        public readonly ContainerSlot Slot;
        public readonly float DeviationMeters;
        public readonly float YawErrorDegrees;
        public readonly string FailReason;

        public PlacementResult(bool valid, ContainerSlot slot, float deviation, float yaw, string failReason)
        {
            Valid = valid; Slot = slot; DeviationMeters = deviation; YawErrorDegrees = yaw; FailReason = failReason;
        }
    }

    /// <summary>Geometry-only checks: support, footprint, orientation. Does not grade.</summary>
    public sealed class PlacementValidator : MonoBehaviour
    {
        [SerializeField] private float maxDeviationMeters = 0.35f;
        [SerializeField] private float maxYawDegrees = 4f;
        [SerializeField] private float supportTolerance = 0.06f;

        private readonly List<ContainerSlot> slots = new List<ContainerSlot>();

        private void Awake() => ServiceLocatorFramework.ServiceLocator.Current.Register(this);

        private void OnDestroy()
        {
            if (ServiceLocatorFramework.ServiceLocator.Current != null && ServiceLocatorFramework.ServiceLocator.Current.Has<PlacementValidator>())
                ServiceLocatorFramework.ServiceLocator.Current.Unregister<PlacementValidator>();
        }

        public void RegisterSlot(ContainerSlot slot) { if (slot && !slots.Contains(slot)) slots.Add(slot); }
        public void UnregisterSlot(ContainerSlot slot) => slots.Remove(slot);

        /// <summary>Nearest free slot whose surface is under the container footprint centre.</summary>
        public ContainerSlot SlotUnder(ContainerCargo cargo, float horizontalRange = 1.5f)
        {
            ContainerSlot best = null;
            float bestD = horizontalRange;
            Vector3 c = cargo.BottomCenter;
            foreach (var s in slots)
            {
                if (!s || (s.Occupied && s.Occupant != cargo)) continue;
                float d = Horizontal(c, s.SurfaceCenter);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>Vertical gap between container bottom and the support beneath it (slot surface). +inf if none.</summary>
        public float SupportGap(ContainerCargo cargo, out ContainerSlot slot)
        {
            slot = SlotUnder(cargo);
            if (!slot) return float.PositiveInfinity;
            return cargo.BottomY - slot.SurfaceCenter.y;
        }

        public bool IsSupported(ContainerCargo cargo) => SupportGap(cargo, out _) <= supportTolerance;

        public PlacementResult Evaluate(ContainerCargo cargo, ContainerSlot expected)
        {
            float gap = SupportGap(cargo, out var slot);
            if (!slot || gap > supportTolerance) return new PlacementResult(false, slot, float.PositiveInfinity, 0f, "Container is not resting on a valid support");
            float dev = Horizontal(cargo.BottomCenter, slot.SurfaceCenter);
            float yaw = Mathf.Abs(Mathf.DeltaAngle(cargo.transform.eulerAngles.y, slot.transform.eulerAngles.y));
            if (yaw > 90f) yaw = 180f - yaw; // containers are symmetric end-to-end
            if (slot.AcceptsFeet != cargo.LengthFeet) return new PlacementResult(false, slot, dev, yaw, "Slot does not accept this container size");
            if (dev > maxDeviationMeters) return new PlacementResult(false, slot, dev, yaw, "Footprint outside the slot tolerance");
            if (yaw > maxYawDegrees) return new PlacementResult(false, slot, dev, yaw, "Container rotated outside tolerance");
            if (expected && slot != expected) return new PlacementResult(false, slot, dev, yaw, "Wrong target slot");
            return new PlacementResult(true, slot, dev, yaw, null);
        }

        private static float Horizontal(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
    }
}
