using PortOps.Data;
using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>
    /// Single owner of interlock rules. Inspects state, returns a typed decision. No duplicated checks in buttons.
    /// Rules here are prototype simulation rules, not OEM safety circuits.
    /// </summary>
    public sealed class CraneSafetyInterlocks : MonoBehaviour
    {
        [SerializeField] private CraneDefinition definition;
        [SerializeField] private SpreaderController spreader;

        public bool EmergencyStopActive { get; private set; }
        public bool GantryUnlocked { get; set; } // e.g. STS staged positioning, RTG yard travel

        public void Configure(CraneDefinition craneDefinition, SpreaderController spreaderController)
        {
            definition = craneDefinition;
            spreader = spreaderController;
            GantryUnlocked = definition.gantryAvailable;
        }

        public bool PowerOn { get; set; }

        public void SetEmergencyStop(bool active) => EmergencyStopActive = active;

        public CommandDecision CanMove(CraneAxisKind axis, float input)
        {
            if (Mathf.Approximately(input, 0f)) return CommandDecision.Allow;
            if (EmergencyStopActive) return CommandDecision.Deny(InterlockReason.EmergencyStopActive);
            if (!PowerOn) return CommandDecision.Deny(InterlockReason.PowerOff);

            switch (axis)
            {
                case CraneAxisKind.Gantry:
                    if (!GantryUnlocked) return CommandDecision.Deny(InterlockReason.GantryDisabled);
                    if (spreader.State == SpreaderState.Loaded || spreader.IsGrounded)
                        if (!definition.gantryEnabledDuringLift) return CommandDecision.Deny(InterlockReason.GantryDisabled);
                    if (spreader.Carried == null && spreader.transform.position.y < (definition != null && definition.craneType == CraneType.RTG ? 7.5f : 12.0f))
                        return CommandDecision.Deny(InterlockReason.SpreaderTooLow);
                    break;
                case CraneAxisKind.Hoist:
                    // hoisting up with partial locks = lifting an insecure load
                    if (input > 0f && spreader.State is SpreaderState.Locking or SpreaderState.Unlocking)
                        return CommandDecision.Deny(InterlockReason.NotAllCornersLocked);
                    break;
                case CraneAxisKind.Trolley:
                    if (spreader.State is SpreaderState.Locking or SpreaderState.Unlocking)
                        return CommandDecision.Deny(InterlockReason.NotAllCornersLocked);
                    if (spreader.IsGrounded && spreader.State != SpreaderState.Contact)
                        return CommandDecision.Deny(InterlockReason.LoadUnsupported); // dragging a seated/locked load
                    if (spreader.Carried == null && spreader.transform.position.y < (definition != null && definition.craneType == CraneType.RTG ? 7.5f : 12.0f))
                        return CommandDecision.Deny(InterlockReason.SpreaderTooLow);
                    break;
            }
            return CommandDecision.Allow;
        }

        public CommandDecision CanLock()
        {
            if (EmergencyStopActive) return CommandDecision.Deny(InterlockReason.EmergencyStopActive);
            if (!PowerOn) return CommandDecision.Deny(InterlockReason.PowerOff);
            if (spreader.State == SpreaderState.Free) return CommandDecision.Deny(InterlockReason.NotAligned);
            if (spreader.State == SpreaderState.Aligned) return CommandDecision.Deny(InterlockReason.NoContact);
            if (spreader.State != SpreaderState.Contact) return CommandDecision.Deny(InterlockReason.NotAligned);
            return CommandDecision.Allow;
        }

        public CommandDecision CanUnlock()
        {
            if (EmergencyStopActive) return CommandDecision.Deny(InterlockReason.EmergencyStopActive);
            // Allow mid-air unlock so operator can drop container and trigger critical consequences
            if (spreader.State != SpreaderState.SetDown && spreader.State != SpreaderState.Locked && spreader.State != SpreaderState.Loaded)
                return CommandDecision.Deny(InterlockReason.NotAllCornersLocked);
            return CommandDecision.Allow;
        }

        /// <summary>Severity of a denied attempt, for the event log.</summary>
        public static EventSeverity SeverityOf(InterlockReason reason) => reason switch
        {
            InterlockReason.LoadUnsupported => EventSeverity.Major,       // unlock while suspended
            InterlockReason.NotAllCornersLocked => EventSeverity.Major,   // lift on partial locks
            InterlockReason.EmergencyStopActive => EventSeverity.Minor,
            _ => EventSeverity.Minor
        };
    }
}
