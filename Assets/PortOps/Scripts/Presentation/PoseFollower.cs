using UnityEngine;

namespace PortOps.Presentation
{
    /// <summary>
    /// Makes an imported model part (hoist block + spreader, a cab lever) copy a simulated transform's position and rotation,
    /// keeping the relative pose it had when the scene started.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class PoseFollower : MonoBehaviour
    {
        [SerializeField] private Transform target;

        private Vector3 localPos;
        private Quaternion localRot;

        public void Configure(Transform followTarget) => target = followTarget;

        private void Start()
        {
            if (!target) { enabled = false; return; }
            localPos = target.InverseTransformPoint(transform.position);
            localRot = Quaternion.Inverse(target.rotation) * transform.rotation;
        }

        private void LateUpdate()
        {
            transform.SetPositionAndRotation(target.TransformPoint(localPos), target.rotation * localRot);
        }
    }
}
