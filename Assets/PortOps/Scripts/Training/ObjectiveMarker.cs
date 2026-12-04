using UnityEngine;

namespace PortOps.Training
{
    /// <summary>
    /// Restrained four-corner brackets around a container footprint (Learn/Explore only, never in Assessment).
    /// Built from thin bars at runtime; follows a target transform.
    /// </summary>
    public sealed class ObjectiveMarker : MonoBehaviour
    {
        [SerializeField] private Material material;
        private Transform target;
        private Vector3 offset;

        public void Configure(Material m) => material = m;

        private void Awake()
        {
            const float hx = 1.3f, hz = 6.2f, arm = 1.2f, t = 0.08f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    Bar(new Vector3(sx * hx, 0, sz * (hz - arm / 2)), new Vector3(t, t, arm));
                    Bar(new Vector3(sx * (hx - arm / 4), 0, sz * hz), new Vector3(arm / 2, t, t));
                }
            gameObject.SetActive(false);
        }

        private void Bar(Vector3 p, Vector3 s)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false); g.transform.localPosition = p; g.transform.localScale = s;
            if (material) g.GetComponent<Renderer>().sharedMaterial = material;
        }

        public void Show(Transform t, Vector3 localOffset) { target = t; offset = localOffset; gameObject.SetActive(t); }
        public void Hide() { target = null; gameObject.SetActive(false); }

        private void LateUpdate()
        {
            if (!target) return;
            transform.SetPositionAndRotation(target.position + target.rotation * offset, Quaternion.Euler(0, target.eulerAngles.y, 0));
            transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.time * 3f));
        }
    }
}
