using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Training
{
    /// <summary>One completion rule. Add a new rule = add an enum value + a subclass + one registry line.</summary>
    public abstract class MissionConditionBase
    {
        public abstract bool IsMet(MissionStepDefinition step, MissionContext ctx);

        // shared helpers
        protected static bool Carried(MissionContext c) => c.Job != null && c.Crane.Spreader.Carried == c.Job.Container;
        protected static bool Over(MissionContext c) => c.Job != null && c.Crane.Spreader.Candidate == c.Job.Container;
        protected static void RememberLockHeight(MissionContext c) { if (Carried(c) && c.LockRope < 0) c.LockRope = c.Crane.Hoist.Position; }
    }

    public sealed class AckPressedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) => c.AckPressed;
    }

    public sealed class TimeElapsedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) => Time.time - c.StepStartTime >= s.parameter;
    }

    public sealed class SpreaderAlignedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            var st = c.Crane.Spreader.State;
            return Carried(c) || (Over(c) && (st == SpreaderState.Aligned || st == SpreaderState.Contact));
        }
    }

    public sealed class SpreaderLandedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            var st = c.Crane.Spreader.State;
            return Carried(c) || (Over(c) && (st == SpreaderState.Contact || st == SpreaderState.Locking));
        }
    }

    public sealed class LockedFourOfFourCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) { RememberLockHeight(c); return Carried(c); }
    }

    public sealed class HoistedByCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            RememberLockHeight(c);
            return Carried(c) && c.Crane.Hoist.Position <= c.LockRope - Mathf.Max(0.5f, s.parameter);
        }
    }

    public sealed class LoadOverTargetCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            if (!Carried(c) || c.Job.Target == null) return false;
            var a = c.Job.Container.transform.position; var b = c.Job.Target.SurfaceCenter; a.y = b.y = 0;
            return Vector3.Distance(a, b) <= Mathf.Max(0.1f, s.parameter);
        }
    }

    public sealed class LoadSetDownCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) =>
            Carried(c) ? c.Crane.Spreader.State == SpreaderState.SetDown : c.Job != null && c.Crane.Spreader.Carried == null && c.LockRope >= 0;
    }

    public sealed class UnlockedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) => c.Job != null && c.Crane.Spreader.Carried == null && c.LockRope >= 0;
    }

    public sealed class PowerOnCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c) => c.Crane.PowerOn;
    }

    public sealed class GantryMovedByCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            if (float.IsNaN(c.GantryStart)) c.GantryStart = c.Crane.Gantry.Position;
            return Mathf.Abs(c.Crane.Gantry.Position - c.GantryStart) >= Mathf.Max(0.5f, s.parameter);
        }
    }

    public sealed class SpreaderClearedCondition : MissionConditionBase
    {
        public override bool IsMet(MissionStepDefinition s, MissionContext c)
        {
            if (c.Job == null || c.Crane == null || c.Crane.Spreader == null) return false;
            if (c.Crane.Spreader.Carried != null) return false;
            float reqHeight = Mathf.Max(1.0f, s.parameter);
            float refY = c.Job.Container != null ? c.Job.Container.TopY : 4.0f;
            return c.Crane.Spreader.transform.position.y >= refY + reqHeight;
        }
    }

    /// <summary>Enum → condition registry.</summary>
    public static class MissionConditions
    {
        private static readonly Dictionary<MissionCondition, MissionConditionBase> Registry = new Dictionary<MissionCondition, MissionConditionBase>
        {
            { MissionCondition.AckPressed, new AckPressedCondition() },
            { MissionCondition.TimeElapsed, new TimeElapsedCondition() },
            { MissionCondition.SpreaderAligned, new SpreaderAlignedCondition() },
            { MissionCondition.SpreaderLanded, new SpreaderLandedCondition() },
            { MissionCondition.LockedFourOfFour, new LockedFourOfFourCondition() },
            { MissionCondition.HoistedBy, new HoistedByCondition() },
            { MissionCondition.LoadOverTarget, new LoadOverTargetCondition() },
            { MissionCondition.LoadSetDown, new LoadSetDownCondition() },
            { MissionCondition.Unlocked, new UnlockedCondition() },
            { MissionCondition.PowerOn, new PowerOnCondition() },
            { MissionCondition.GantryMovedBy, new GantryMovedByCondition() },
            { MissionCondition.SpreaderCleared, new SpreaderClearedCondition() },
        };

        public static bool Evaluate(MissionStepDefinition step, MissionContext ctx) =>
            Registry.TryGetValue(step.condition, out var rule) && rule.IsMet(step, ctx);
    }
}
