using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Training
{
    /// <summary>Which cabin control a step points at (highlight + arrow).</summary>
    public enum MissionControl { None, Ack, Lock, Unlock, EStop, Reset, LeftStick, RightStick, Power }

    /// <summary>Which world marker (corner brackets) a step shows.</summary>
    public enum MissionMarker { None, Source, Target }

    /// <summary>How a step is completed. Evaluated by MissionConditions; parameter meaning depends on the type.</summary>
    public enum MissionCondition
    {
        AckPressed,          // operator presses the ACK console button (or Enter)
        SpreaderAligned,     // spreader over the job container (Aligned/Contact)
        SpreaderLanded,      // spreader resting on the job container
        LockedFourOfFour,    // job container locked to the spreader
        HoistedBy,           // carried container lifted by <parameter> metres since lock
        LoadOverTarget,      // carried container within <parameter> m horizontally of the target slot
        LoadSetDown,         // carried container resting on a support
        Unlocked,            // container released
        TimeElapsed,         // <parameter> seconds since the step started
        PowerOn,             // crane powered with the START button
        GantryMovedBy,       // crane travelled <parameter> metres along its gantry since the step started
        SpreaderCleared      // spreader hoisted up clear of the released container by <parameter> metres
    }

    [Serializable]
    public sealed class MissionStepDefinition
    {
        public string id = "step";
        [Tooltip("Short heading shown on the side panel list")] public string title = "Step";
        [Tooltip("One short action line shown in the big front prompt. Tokens: {container} {source} {target}")]
        public string doText = "Press ACK";
        [TextArea(2, 5), Tooltip("Longer explanation on the side panel. Same tokens.")] public string detail = "";
        public MissionControl highlight = MissionControl.Ack;
        public MissionMarker marker = MissionMarker.None;
        public MissionCondition condition = MissionCondition.AckPressed;
        public float parameter;
        [Tooltip("Logged to the session report as a checklist acknowledgement")] public bool isChecklistItem;
        [Tooltip("Run once per session (briefing) instead of once per job")] public bool oncePerSession;
    }

    /// <summary>
    /// Linear mission guide authored as data. One asset per scenario + mode (e.g. STS-01 / Learn).
    /// The runner plays steps in order; no lesson text lives in code.
    /// </summary>
    [CreateAssetMenu(menuName = "PORT OPS/Mission Definition", fileName = "Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string scenarioId = "STS-01";
        public SessionMode mode = SessionMode.Learn;
        [Tooltip("Off for Assessment: no highlights, arrows, markers or detail text")] public bool showGuidance = true;
        public string displayName = "GUIDED TRAINING";
        public List<MissionStepDefinition> steps = new List<MissionStepDefinition>();
    }
}
