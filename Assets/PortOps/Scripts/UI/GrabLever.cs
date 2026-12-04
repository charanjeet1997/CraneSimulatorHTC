using PortOps.Controllers;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PortOps.UI
{
    /// <summary>
    /// Virtual Lever scheme (brief: experimental, alongside Direct Thumbstick). Grab the joystick with the GRIP button
    /// (hand near it, or by ray) and push the hand forward / back. Hand travel of ±10 cm = full lever. Release = spring back to centre.
    /// Feeds CraneInputReader so the crane gets the same command path as the thumbsticks.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class GrabLever : MonoBehaviour
    {
        [SerializeField] private CraneInputReader input;
        [SerializeField] private bool leftLever = true;
        [SerializeField] private float fullTravel = 0.10f;

        private IXRSelectInteractor hand;
        private Vector3 grabStart;

        public void Configure(CraneInputReader reader, bool left) { input = reader; leftLever = left; }

        private void Awake()
        {
            var i = GetComponent<XRSimpleInteractable>();
            i.selectEntered.AddListener(e => { hand = e.interactorObject; grabStart = Frame.InverseTransformPoint(hand.transform.position); });
            i.selectExited.AddListener(_ => { hand = null; input?.SetLever(leftLever, null); });
        }

        private void Update()
        {
            if (hand == null || !input) return;
            // measured in the cabin's own frame: the cabin (and the operator's hand) ride on the moving trolley,
            // so world-space deltas would feed the crane's own motion back into the lever.
            // Cabin +x = towards the window = push forward.
            Vector3 now = Frame.InverseTransformPoint(hand.transform.position);
            float v = (now.x - grabStart.x) / fullTravel;
            input.SetLever(leftLever, Mathf.Clamp(v, -1f, 1f));
        }

        private Transform Frame => transform.parent ? transform.parent : transform;
    }
}
