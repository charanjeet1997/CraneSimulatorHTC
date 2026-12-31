using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PortOps.UI
{
    /// <summary>
    /// Physical cabin push button (WorldSpaceButton states: normal / hover / pressed / highlighted-for-guidance / disabled).
    /// Works with the controller ray (point + trigger) and with direct poke. Cap travels in when pressed.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ConsoleButton : MonoBehaviour
    {
        [SerializeField] private Renderer cap;
        [SerializeField] private Color baseColor = Color.grey;
        [SerializeField] private float travel = 0.012f;
        [SerializeField] private UnityEvent onPressed = new UnityEvent();

        private XRSimpleInteractable interactable;
        private MaterialPropertyBlock mpb;
        private Vector3 capRest;
        private Vector3 reachOffset;

        internal void SetReachOffset(Vector3 worldOffset)
        {
            if (cap && !cap.transform.IsChildOf(transform))
                reachOffset = cap.transform.parent.InverseTransformVector(worldOffset);
        }
        private float pressedUntil;
        private bool hovered;

        public bool Highlighted { get; set; }
        public UnityEvent OnPressed => onPressed;

        public void Configure(Renderer capRenderer, Color color) { cap = capRenderer; baseColor = color; }

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            mpb = new MaterialPropertyBlock();
            if (cap) capRest = cap.transform.localPosition;
            interactable.selectEntered.AddListener(_ => Press());
            interactable.hoverEntered.AddListener(_ => hovered = true);
            interactable.hoverExited.AddListener(_ => hovered = false);
        }

        [SerializeField] private AudioCue pressCue = AudioCue.UiClick;

        public void Press()
        {
            pressedUntil = Time.time + 0.18f;
            PortOps.Managers.AudioCuePlayer.PlayCue(pressCue, transform.position);
            onPressed.Invoke();
        }

        private void Update()
        {
            if (!cap) return;
            bool pressed = Time.time < pressedUntil;
            // press along this button's own down axis, so imported caps with a different local frame still travel inwards
            var p = cap.transform.parent;
            Vector3 down = p ? p.InverseTransformVector(-transform.up * travel) : -Vector3.up * travel;
            cap.transform.localPosition = capRest + reachOffset + (pressed ? down : Vector3.zero);
            float pulse = Highlighted ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6f) : 0f;
            var c = baseColor * (hovered ? 1.35f : 1f);
            cap.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", baseColor * (pulse * 2.5f + (hovered ? 0.4f : 0f)));
            cap.SetPropertyBlock(mpb);
        }
    }
}
