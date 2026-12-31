using UnityEngine;

namespace PortOps.Presentation
{
    /// <summary>
    /// Spreader CCTV (real STS cabs show a downward camera on the spreader/trolley).
    /// Renders a small RenderTexture at a reduced, configurable rate to keep Quest cost low.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SpreaderCamera : MonoBehaviour
    {
        [SerializeField] private RenderTexture target;
        [SerializeField, Range(1, 60)] private int framesPerSecond = 15;
        [SerializeField] private float farClip = 60f;

        private Camera cam;
        private float next;

        public void Configure(RenderTexture rt) => target = rt;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.allowMSAA = false;
            cam.allowHDR = false;
            var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (data) { data.renderShadows = false; data.renderPostProcessing = false; }
            cam.enabled = false;               // rendered manually at the configured rate
            cam.targetTexture = target;
            cam.farClipPlane = farClip;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
        }

        private void LateUpdate()
        {
            if (!target || !Application.isFocused || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f / framesPerSecond;
            cam.Render();
        }
    }
}
