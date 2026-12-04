using System;
using UnityEngine;

namespace PortOps.Data
{
    [Serializable]
    public struct AxisSettings
    {
        public float min;          // m
        public float max;          // m
        public float maxSpeed;     // m/s
        public float acceleration; // m/s^2
        public float start;        // m
    }

    /// <summary>Authored crane tuning. PLACEHOLDER values until verified against a real crane. Never mutate at runtime.</summary>
    [CreateAssetMenu(menuName = "PORT OPS/Crane Definition", fileName = "CraneDefinition")]
    public sealed class CraneDefinition : ScriptableObject
    {
        public string profileId = "STS_TRAINING_01";
        public CraneType craneType = CraneType.STS;

        public AxisSettings hoist = new AxisSettings { min = 2f, max = 40f, maxSpeed = 1.5f, acceleration = 0.6f, start = 25f };
        public AxisSettings trolley = new AxisSettings { min = -15f, max = 45f, maxSpeed = 3f, acceleration = 0.5f, start = 0f };
        public AxisSettings gantry = new AxisSettings { min = -20f, max = 20f, maxSpeed = 0.8f, acceleration = 0.3f, start = 0f };
        [Tooltip("Gantry travel can be used at all (STS: along the quay, RTG: along the yard lane)")]
        public bool gantryAvailable = true;
        [Tooltip("STS: false = gantry blocked while a load hangs or the spreader is landed. RTG: true.")]
        public bool gantryEnabledDuringLift;

        [Header("Spreader")]
        public float alignTolerance = 0.15f;   // m horizontal
        public float alignYawTolerance = 3f;   // deg
        public float contactTolerance = 0.05f; // m vertical
        public float lockDuration = 1.2f;      // s, four corners engage over this time
        public float unlockDuration = 1.0f;

        [Header("Sway")]
        public float swayDamping = 0.25f;
        public float highSwayDegrees = 3.5f;
        public float minRopeLength = 0.5f;
    }
}
