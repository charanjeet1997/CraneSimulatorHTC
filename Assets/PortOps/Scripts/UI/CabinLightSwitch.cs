using UnityEngine;

namespace PortOps.UI
{
    public sealed class CabinLightSwitch : MonoBehaviour
    {
        [SerializeField] private Light lamp;
        [SerializeField] private Renderer[] strips;
        [SerializeField] private Material lit, dark;
        [SerializeField] private Transform lever;
        [SerializeField] private Vector3 onPosition, offPosition;
        [SerializeField] private Quaternion onRotation, offRotation;

        public void Configure(Light source, Renderer[] fixtures, Material bright, Material dim, Transform toggle)
        {
            lamp = source;
            strips = fixtures;
            lit = bright;
            dark = dim;
            lever = toggle;
            onPosition = toggle.localPosition;
            onRotation = toggle.localRotation;
            var flip = Quaternion.AngleAxis(53.13f, transform.forward);
            var hinge = transform.TransformPoint(.035f, 0, 0);
            offPosition = toggle.parent.InverseTransformPoint(hinge + flip * (toggle.position - hinge));
            offRotation = Quaternion.Inverse(toggle.parent.rotation) * flip * toggle.rotation;
            Apply(false);
        }

        public void Toggle() => Apply(!lamp.enabled);

        private void Apply(bool on)
        {
            lamp.enabled = on;
            foreach (var strip in strips) strip.sharedMaterial = on ? lit : dark;
            lever.SetLocalPositionAndRotation(on ? onPosition : offPosition, on ? onRotation : offRotation);
        }
    }
}
