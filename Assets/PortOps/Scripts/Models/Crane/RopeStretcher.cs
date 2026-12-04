using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>Visual only: stretches a rope mesh between the sway pivot (parent) and the spreader.</summary>
    public sealed class RopeStretcher : MonoBehaviour
    {
        [SerializeField] private Transform spreader;

        public void Configure(Transform s) => spreader = s;

        private void LateUpdate()
        {
            if (!spreader) return;
            float len = -spreader.localPosition.y;
            transform.localPosition = new Vector3(0, -len / 2f, 0);
            var s = transform.localScale; s.y = len; transform.localScale = s;
        }
    }
}
