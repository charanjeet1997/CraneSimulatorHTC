using UnityEngine;

namespace PortOps.Presentation
{
    /// <summary>
    /// Visual only: stretches one imported wire-rope fall (mesh length along local Z) between its fixed top point on the trolley
    /// and its lower sheave on the hoist block. Runs after PoseFollower so it uses the hoist block's pose for this frame.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(200)]
    public sealed class ModelRopeFall : MonoBehaviour
    {
        [SerializeField] private Transform bottomAnchor;
        [SerializeField] private Vector3 topInParent;
        [SerializeField] private Vector3 bottomInAnchor;
        [SerializeField] private float meshLength = 1f;

        public void Configure(Transform bottom, Vector3 top, Vector3 bottomLocal, float length)
        {
            bottomAnchor = bottom; topInParent = top; bottomInAnchor = bottomLocal; meshLength = length;
        }

        private void LateUpdate()
        {
            var p = transform.parent;
            if (!bottomAnchor || !p || meshLength <= 0f) return;
            Vector3 a = p.TransformPoint(topInParent), b = bottomAnchor.TransformPoint(bottomInAnchor);
            Vector3 d = a - b; float len = d.magnitude;
            if (len < 1e-4f) return;
            if (!Application.isPlaying && Mathf.Abs(transform.lossyScale.z * meshLength - len) < 1e-3f) return;   // edit mode: already fitted
            transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(d / len, transform.up));
            var s = transform.localScale; s.z = len / (meshLength * p.lossyScale.z); transform.localScale = s;
        }
    }
}
