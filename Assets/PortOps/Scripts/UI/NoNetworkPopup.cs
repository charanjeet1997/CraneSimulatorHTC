using TMPro;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// Startup popup shown while the network is not reachable (UISystem popup, shown via ViewController).
    /// World-space for VR: placed in front of the headset when shown and gently follows the view. No buttons:
    /// it hides itself once SessionFlowController sees the network again.
    /// </summary>
    public sealed class NoNetworkPopup : UISystem.Popup
    {
        public const string TitleText = "Not Connected to Network";
        public const string MessageText = "Connect to network to continue";

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private float distance = 1.6f;
        [SerializeField] private float followSpeed = 3f;

        public override void Awake()
        {
            base.Awake();
            if (title) title.text = TitleText;
            if (message) message.text = MessageText;
        }

        public override void Show()
        {
            base.Show();
            if (canvas && !canvas.worldCamera) canvas.worldCamera = Camera.main;
            Follow(1f);
        }

        private void LateUpdate()
        {
            if (isActive) Follow(Time.unscaledDeltaTime * followSpeed);
        }

        /// <summary>Keeps the panel level, in front of the user at eye height.</summary>
        private void Follow(float t)
        {
            var cam = Camera.main;
            if (!cam) return;
            var head = cam.transform;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
            forward.Normalize();
            var targetPos = head.position + forward * distance;
            var targetRot = Quaternion.LookRotation(forward, Vector3.up);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(t)),
                Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(t)));
        }
    }
}
