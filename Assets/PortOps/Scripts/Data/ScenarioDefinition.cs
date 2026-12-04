using System;
using UnityEngine;

namespace PortOps.Data
{
    [Serializable]
    public struct JobDefinition
    {
        public string jobId;          // e.g. "STS-01/1"
        public string containerId;    // ISO-like, fictional
        public string sourceSlotId;
        public string targetSlotId;
    }

    /// <summary>Handcrafted exercise. No procedural generation in MVP.</summary>
    [CreateAssetMenu(menuName = "PORT OPS/Scenario Definition", fileName = "ScenarioDefinition")]
    public sealed class ScenarioDefinition : ScriptableObject
    {
        public string scenarioId = "STS-01";
        public int scenarioVersion = 1;
        public string title = "First container: ship to truck";
        public CraneType craneType = CraneType.STS;
        public SessionMode[] allowedModes = { SessionMode.Explore, SessionMode.Learn, SessionMode.Assessment };
        public JobDefinition[] jobs;
        [Tooltip("Designer reference time used for efficiency scoring (s).")]
        public float referenceDurationSeconds = 240f;
        public string[] checklistItems = { "Inspect work zone", "Check equipment status", "Review hand controls", "Confirm work order" };
    }
}
