using PortOps.Data;
using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>
    /// One motion axis (hoist / trolley / gantry). Accel-limited speed toward input * maxSpeed, clamped to limits.
    /// Trolley and gantry move <see cref="target"/> along a local axis. Hoist only tracks rope length; sway/spreader read it.
    /// </summary>
    public sealed class CraneAxis : MonoBehaviour, ICraneMotionAxis
    {
        [SerializeField] private CraneAxisKind kind;
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localDirection = Vector3.right;

        private AxisSettings settings;
        private float minOverride = float.NegativeInfinity;

        public CraneAxisKind Kind => kind;
        public float Position { get; private set; }
        public float Velocity { get; private set; }
        public float Acceleration { get; private set; }
        public bool AtLimit { get; private set; }

        public void Configure(CraneAxisKind axisKind, Transform moved, Vector3 direction, AxisSettings axisSettings)
        {
            kind = axisKind;
            target = moved;
            localDirection = direction;
            Initialize(axisSettings);
        }

        public void Initialize(AxisSettings axisSettings)
        {
            settings = axisSettings;
            Position = Mathf.Clamp(settings.start, settings.min, settings.max);
            Velocity = 0f;
            Acceleration = 0f;
            Apply();
        }

        /// <summary>Dynamic lower bound (e.g. hoist rope cannot pay out further while spreader rests on cargo).</summary>
        public void SetDynamicMax(float value) => minOverride = value;
        public void ClearDynamicMax() => minOverride = float.NegativeInfinity;

        public void ApplyInput(float normalized, float dt)
        {
            float desired = Mathf.Clamp(normalized, -1f, 1f) * settings.maxSpeed;
            float prev = Velocity;
            Velocity = Mathf.MoveTowards(Velocity, desired, settings.acceleration * dt);

            float max = float.IsNegativeInfinity(minOverride) ? settings.max : Mathf.Min(settings.max, minOverride);
            float next = Position + Velocity * dt;
            AtLimit = false;
            if (next <= settings.min) { next = settings.min; if (Velocity < 0f) Velocity = 0f; AtLimit = true; }
            if (next >= max) { next = Mathf.Max(settings.min, max); if (Velocity > 0f) Velocity = 0f; AtLimit = true; }

            Acceleration = dt > 0f ? (Velocity - prev) / dt : 0f;
            Position = next;
            Apply();
        }

        public void Stop()
        {
            Velocity = 0f;
            Acceleration = 0f;
        }

        private void Apply()
        {
            if (!target || kind == CraneAxisKind.Hoist) return;
            Vector3 d = localDirection.normalized;
            Vector3 p = target.localPosition;
            target.localPosition = p - d * Vector3.Dot(p, d) + d * Position; // move along axis only, keep other components
        }
    }
}
