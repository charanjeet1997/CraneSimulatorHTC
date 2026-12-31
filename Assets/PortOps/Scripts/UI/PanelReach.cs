using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PortOps.UI
{
    // Both control pods share the cabin's +X axis. The side switches travel with their pods.
    [DefaultExecutionOrder(-10)]
    public sealed class PanelReach : MonoBehaviour
    {
        [SerializeField] private Transform[] parts;
        private Vector3[] rest, axis;
        private ConsoleButton[] buttons;
        private XRSimpleInteractable[] inputs;
        private int step;
        private float distance;

        public void Configure(Transform[] controls) => parts = controls;

        private void Start()
        {
            rest = new Vector3[parts.Length];
            axis = new Vector3[parts.Length];
            buttons = new ConsoleButton[parts.Length];
            inputs = new XRSimpleInteractable[parts.Length];
            var forward = transform.TransformVector(Vector3.right);
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                rest[i] = part.localPosition;
                axis[i] = part.parent.InverseTransformVector(forward);
                buttons[i] = part.GetComponent<ConsoleButton>();
                inputs[i] = part.GetComponent<XRSimpleInteractable>();
            }
        }

        public void Forward() => step = Mathf.Min(5, step + 1);
        public void Backward() => step = Mathf.Max(-5, step - 1);

        private void Update() => Advance(Time.deltaTime);

        private void Advance(float dt)
        {
            float target = step * .02f;
            if (distance == target) return;
            // Keep a held lever stationary until released.
            foreach (var input in inputs)
                if (input && input.isSelected) return;
            distance = Mathf.MoveTowards(distance, target, .16f * dt);
            for (int i = 0; i < parts.Length; i++)
            {
                var offset = axis[i] * distance;
                parts[i].localPosition = rest[i] + offset;
                if (buttons[i]) buttons[i].SetReachOffset(transform.TransformVector(Vector3.right * distance));
            }
        }
    }
}
