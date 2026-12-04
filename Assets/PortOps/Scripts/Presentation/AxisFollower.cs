using UnityEngine;

namespace PortOps.Presentation
{
    /// <summary>
    /// Makes a visual part (e.g. the imported model's trolley carriage) follow a simulated transform
    /// along one local axis of a shared parent, keeping the offset it had when the scene started.
    /// </summary>
    public sealed class AxisFollower : MonoBehaviour
    {
        public enum Axis { X, Y, Z }

        [SerializeField] private Transform target;
        [SerializeField] private Transform space;   // common parent both are measured in
        [SerializeField] private Axis axis = Axis.X;

        private float offset;

        public void Configure(Transform followTarget, Transform measureSpace, Axis followAxis)
        {
            target = followTarget; space = measureSpace; axis = followAxis;
        }

        private void Start()
        {
            if (!target || !space) { enabled = false; return; }
            offset = Get(space.InverseTransformPoint(transform.position)) - Get(space.InverseTransformPoint(target.position));
        }

        private void LateUpdate()
        {
            var mine = space.InverseTransformPoint(transform.position);
            float want = Get(space.InverseTransformPoint(target.position)) + offset;
            if (Mathf.Approximately(Get(mine), want)) return;
            Set(ref mine, want);
            transform.position = space.TransformPoint(mine);
        }

        private float Get(Vector3 v) => axis == Axis.X ? v.x : axis == Axis.Y ? v.y : v.z;
        private void Set(ref Vector3 v, float f) { if (axis == Axis.X) v.x = f; else if (axis == Axis.Y) v.y = f; else v.z = f; }
    }
}
