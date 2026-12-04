using PortOps.Controllers;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>Tilts a cabin joystick to mirror the thumbstick input, and pulses its collar when guidance points at it.</summary>
    public sealed class JoystickVisual : MonoBehaviour
    {
        [SerializeField] private CraneInputReader input;
        [SerializeField] private bool leftStick = true;
        [SerializeField] private Renderer collar;
        [SerializeField] private float maxTilt = 22f;

        private MaterialPropertyBlock mpb;
        public bool Highlighted { get; set; }

        public void Configure(CraneInputReader reader, bool left, Renderer collarRenderer) { input = reader; leftStick = left; collar = collarRenderer; }

        private void Update()
        {
            if (!input) return;
            var v = leftStick ? input.LastLeft : input.LastRight;
            // forward on the stick = towards the window (+x in cabin space)
            transform.localRotation = Quaternion.Euler(v.x * maxTilt, 0f, -v.y * maxTilt);
            if (!collar) return;
            mpb ??= new MaterialPropertyBlock();
            float pulse = Highlighted ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6f) : 0f;
            collar.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", new Color(0.18f, 0.83f, 0.9f) * pulse * 2.5f);
            collar.SetPropertyBlock(mpb);
        }
    }
}
