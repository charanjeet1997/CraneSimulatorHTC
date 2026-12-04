using FlowSystem;
using PortOps.Assessment;
using PortOps.Controllers;
using UnityEngine;

namespace PortOps.Training
{
    /// <summary>Live state the conditions read. Owned by MissionRunner.</summary>
    public sealed class MissionContext
    {
        public CraneController Crane;
        public JobController Job;
        public bool AckPressed;
        public float StepStartTime;
        public float LockRope = -1f;
        public float GantryStart = float.NaN;
    }

    /// <summary>One step of the linear mission (ExternalFramework FlowSystem node).</summary>
    public sealed class MissionStepNode : FlowNode
    {
        public readonly MissionStepDefinition Def;
        public readonly int Index;
        private readonly MissionContext ctx;

        public MissionStepNode(MissionStepDefinition def, int index, MissionContext context) { Def = def; Index = index; ctx = context; }

        public override void Enter()
        {
            ctx.StepStartTime = Time.time;
            ctx.AckPressed = false;
            ctx.GantryStart = float.NaN;
        }

        public override bool ValidateFlow() => MissionConditions.Evaluate(Def, ctx);

        public override void Exit()
        {
            if (Def.isChecklistItem) SimEvents.Raise(SimEventTypes.ChecklistAck, EventSeverity.Info, "Checklist: " + Def.title);
        }
    }

}
