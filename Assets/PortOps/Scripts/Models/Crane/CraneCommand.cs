using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>One frame of operator intent. Axes are clamped to [-1,1] here, nowhere else.</summary>
    public readonly struct CraneCommand
    {
        public readonly float Trolley;
        public readonly float Hoist;   // +1 = hoist up
        public readonly float Gantry;
        public readonly bool RequestLock;
        public readonly bool RequestUnlock;
        public readonly bool EmergencyStop;

        public CraneCommand(float trolley, float hoist, float gantry, bool requestLock, bool requestUnlock, bool emergencyStop)
        {
            Trolley = Mathf.Clamp(trolley, -1f, 1f);
            Hoist = Mathf.Clamp(hoist, -1f, 1f);
            Gantry = Mathf.Clamp(gantry, -1f, 1f);
            RequestLock = requestLock;
            RequestUnlock = requestUnlock;
            EmergencyStop = emergencyStop;
        }

        public static readonly CraneCommand None = new CraneCommand(0, 0, 0, false, false, false);
    }

    /// <summary>Result of an interlock check. Reason is shown to the user and logged.</summary>
    public readonly struct CommandDecision
    {
        public readonly bool Allowed;
        public readonly InterlockReason Reason;

        private CommandDecision(bool allowed, InterlockReason reason) { Allowed = allowed; Reason = reason; }

        public static readonly CommandDecision Allow = new CommandDecision(true, InterlockReason.None);
        public static CommandDecision Deny(InterlockReason reason) => new CommandDecision(false, reason);
    }
}
