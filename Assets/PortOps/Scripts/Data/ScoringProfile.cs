using UnityEngine;

namespace PortOps.Data
{
    /// <summary>Prototype rubric. Weights and gates are PLACEHOLDERS, not certified standards.</summary>
    [CreateAssetMenu(menuName = "PORT OPS/Scoring Profile", fileName = "ScoringProfile")]
    public sealed class ScoringProfile : ScriptableObject
    {
        public int version = 1;

        [Header("Weights (sum to 1)")]
        public float safetyWeight = 0.40f;
        public float accuracyWeight = 0.25f;
        public float loadControlWeight = 0.20f;
        public float efficiencyWeight = 0.15f;

        [Header("Gates")]
        public int passScore = 75;
        public int minSafetyScore = 80;
        public bool requireAllJobs = true;
        public int needsPracticeFloor = 60;

        [Header("Penalties (points off a category's 100)")]
        public float minorSafetyPenalty = 4f;
        public float majorSafetyPenalty = 12f;
        public float criticalSafetyPenalty = 40f;
        public float interlockAttemptPenalty = 3f;
        public float collisionPenalty = 15f;

        [Header("Accuracy / load control")]
        public float perfectPlacementMeters = 0.05f;
        public float worstPlacementMeters = 0.60f;
        public float idealPeakSwayDegrees = 1.5f;
        public float worstPeakSwayDegrees = 8f;
        public float highSwayEventPenalty = 5f;
    }
}
