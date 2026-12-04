using PortOps.Crane;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortOps.Controllers
{
    /// <summary>
    /// Direct Thumbstick scheme (Quest via OpenXR). Left stick Y = trolley, right stick Y = hoist, right stick X = gantry.
    /// A/X = lock, B/Y = unlock, both grips + right trigger = E-stop. Left-handed swaps sticks. Keyboard fallback for desk testing.
    /// Several bindings per action so generic XR, OpenXR Oculus Touch and Meta Touch Plus profiles all work.
    /// </summary>
    public sealed class CraneInputReader : MonoBehaviour, ICraneCommandSource
    {
        [SerializeField] private bool leftHanded;
        [SerializeField] private float deadZone = 0.15f;

        private InputAction leftStick, rightStick, lockA, unlockB, estop, any;

        public bool LeftHanded { get => leftHanded; set => leftHanded = value; }
        public Vector2 LastLeft { get; private set; }
        public Vector2 LastRight { get; private set; }
        public bool ControllersSeen { get; private set; }
        public bool LockHeld { get; private set; }
        public bool UnlockHeld { get; private set; }

        /// <summary>Lobby / onboarding: poll input without a crane driving ReadCommand.</summary>
        public void Poll() => ReadCommand();
        public InputAction Confirm => lockA;

        private float? leverLeft, leverRight;
        /// <summary>Virtual Lever value (-1..1) or null when released. Overrides that stick's Y axis while held.</summary>
        public void SetLever(bool left, float? value) { if (left) leverLeft = value; else leverRight = value; if (value.HasValue) ControllersSeen = true; }

        private static InputAction Stick(string name, string hand)
        {
            var a = new InputAction(name, InputActionType.Value, expectedControlType: "Vector2");
            a.AddBinding($"<XRController>{{{hand}}}/{{Primary2DAxis}}");
            a.AddBinding($"<XRController>{{{hand}}}/thumbstick");
            a.AddBinding($"<OculusTouchController>{{{hand}}}/thumbstick");
            a.AddBinding($"<MetaQuestTouchPlusController>{{{hand}}}/thumbstick");
            return a;
        }

        private static InputAction Button(string name, string usage, string control)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (var hand in new[] { "LeftHand", "RightHand" })
            {
                a.AddBinding($"<XRController>{{{hand}}}/{{{usage}}}");
                a.AddBinding($"<XRController>{{{hand}}}/{control}");
            }
            return a;
        }

        private void Awake()
        {
            leftStick = Stick("LeftStick", "LeftHand");
            rightStick = Stick("RightStick", "RightHand");
            lockA = Button("Lock", "PrimaryButton", "primaryButton");
            unlockB = Button("Unlock", "SecondaryButton", "secondaryButton");
            estop = new InputAction("EStop", InputActionType.Button);
            estop.AddCompositeBinding("TwoModifiers")
                .With("Modifier1", "<XRController>{LeftHand}/{GripButton}")
                .With("Modifier2", "<XRController>{RightHand}/{GripButton}")
                .With("Binding", "<XRController>{RightHand}/{TriggerButton}");
            any = new InputAction("AnyXR", InputActionType.PassThrough, "<XRController>/*");
        }

        private void OnEnable() { foreach (var a in All()) a.Enable(); }
        private void OnDisable() { foreach (var a in All()) a.Disable(); }
        private InputAction[] All() => new[] { leftStick, rightStick, lockA, unlockB, estop, any };

        public CraneCommand ReadCommand()
        {
            Vector2 l = leftStick.ReadValue<Vector2>(), r = rightStick.ReadValue<Vector2>();
            if (any.activeControl != null) ControllersSeen = true;
            if (leverLeft.HasValue) l.y = leverLeft.Value;
            if (leverRight.HasValue) r.y = leverRight.Value;
            LastLeft = l; LastRight = r;
            LockHeld = lockA.IsPressed(); UnlockHeld = unlockB.IsPressed();
            if (leftHanded) (l, r) = (r, l);
            float trolley = l.y, hoist = r.y, gantry = r.x;
            bool lk = lockA.IsPressed(), ul = unlockB.IsPressed(), es = estop.IsPressed();

            var k = Keyboard.current;
            if (k != null)
            {
                trolley += (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                hoist += (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0);
                gantry += (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0);
                lk |= k.lKey.isPressed; ul |= k.uKey.isPressed; es |= k.spaceKey.isPressed;
            }
            return new CraneCommand(Dz(trolley), Dz(hoist), Dz(gantry), lk, ul, es);
        }

        private float Dz(float v) => Mathf.Abs(v) < deadZone ? 0f : v;
    }
}
