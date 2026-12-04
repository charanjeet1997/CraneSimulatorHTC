using System;
using System.Collections.Generic;
using PortOps.Controllers;
using UnityEngine;

namespace PortOps.Training
{
    /// <summary>What the player must physically do to finish an onboarding page.</summary>
    public enum OnboardingRequirement { PressNext, LeftStickForward, LeftStickBack, RightStickForward, RightStickBack, PressA, PressB }

    /// <summary>Which live meter the page shows (so the player sees the controller working).</summary>
    public enum OnboardingMeter { None, LeftStick, RightStick, Buttons }

    [Serializable]
    public sealed class OnboardingPage
    {
        public string title = "Welcome";
        [TextArea(1, 3), Tooltip("One short sentence. Plain words.")] public string instruction = "";
        [TextArea(1, 2), Tooltip("Optional small hint under the instruction")] public string hint = "";
        public OnboardingRequirement requirement = OnboardingRequirement.PressNext;
        public OnboardingMeter meter = OnboardingMeter.None;
        [Tooltip("Shown when the action is done, before moving on")] public string success = "Great!";
    }

    /// <summary>Hands-on onboarding authored as data: each page = one action the player performs.</summary>
    [CreateAssetMenu(menuName = "PORT OPS/Onboarding Definition", fileName = "Onboarding")]
    public sealed class OnboardingDefinition : ScriptableObject
    {
        public List<OnboardingPage> pages = new List<OnboardingPage>();
    }

    // ---------------------------------------------------------------- requirements: enum -> rule registry
    public abstract class OnboardingRuleBase
    {
        public abstract bool IsDone(CraneInputReader input, bool nextPressed);
    }

    public sealed class PressNextRule : OnboardingRuleBase { public override bool IsDone(CraneInputReader i, bool next) => next; }
    public sealed class StickRule : OnboardingRuleBase
    {
        private readonly bool left; private readonly float sign;
        public StickRule(bool left, float sign) { this.left = left; this.sign = sign; }
        public override bool IsDone(CraneInputReader i, bool next) => i && (left ? i.LastLeft.y : i.LastRight.y) * sign > 0.7f;
    }
    public sealed class ButtonRule : OnboardingRuleBase
    {
        private readonly bool lockButton;
        public ButtonRule(bool lockButton) { this.lockButton = lockButton; }
        public override bool IsDone(CraneInputReader i, bool next) => i && (lockButton ? i.LockHeld : i.UnlockHeld);
    }

    public static class OnboardingRules
    {
        private static readonly Dictionary<OnboardingRequirement, OnboardingRuleBase> Registry = new Dictionary<OnboardingRequirement, OnboardingRuleBase>
        {
            { OnboardingRequirement.PressNext, new PressNextRule() },
            { OnboardingRequirement.LeftStickForward, new StickRule(true, 1f) },
            { OnboardingRequirement.LeftStickBack, new StickRule(true, -1f) },
            { OnboardingRequirement.RightStickForward, new StickRule(false, 1f) },
            { OnboardingRequirement.RightStickBack, new StickRule(false, -1f) },
            { OnboardingRequirement.PressA, new ButtonRule(true) },
            { OnboardingRequirement.PressB, new ButtonRule(false) },
        };
        public static bool IsDone(OnboardingRequirement r, CraneInputReader input, bool nextPressed) =>
            Registry.TryGetValue(r, out var rule) && rule.IsDone(input, nextPressed);
    }
}
