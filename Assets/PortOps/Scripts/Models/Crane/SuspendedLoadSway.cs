using PortOps.Data;
using UnityEngine;

namespace PortOps.Crane
{
    /// <summary>
    /// 2-axis damped pendulum: theta'' = -(g/L) sin(theta) - damping*theta' - a/L.
    /// Drives <see cref="swayPivot"/> rotation (hangs under the trolley head). Spreader is placed at -L under the pivot.
    /// Anti-sway assist only in assisted modes; never in Assessment.
    /// </summary>
    public sealed class SuspendedLoadSway : MonoBehaviour
    {
        private const float G = 9.81f;

        [SerializeField] private Transform swayPivot;
        [SerializeField] private Transform spreader;

        private CraneDefinition definition;
        private float thetaX, omegaX; // swing in trolley direction (rotates about pivot Z)
        private float thetaZ, omegaZ; // swing in gantry direction (rotates about pivot X)

        public float AntiSwayAssist { get; set; } // 0 = off. Extra damping, assisted modes only.
        public bool Grounded { get; set; }        // spreader resting on cargo/support: pendulum pinned
        public float RopeLength { get; private set; }
        public float SwayDegrees => Mathf.Rad2Deg * Mathf.Sqrt(thetaX * thetaX + thetaZ * thetaZ);

        public void Configure(Transform pivot, Transform spreaderTransform, CraneDefinition craneDefinition)
        {
            swayPivot = pivot;
            spreader = spreaderTransform;
            definition = craneDefinition;
        }

        public void Simulate(float ropeLength, float trolleyAccel, float gantryAccel, float dt)
        {
            RopeLength = Mathf.Max(definition ? definition.minRopeLength : 0.5f, ropeLength);

            if (Grounded)
            {
                thetaX = Mathf.MoveTowards(thetaX, 0f, dt * 0.5f);
                thetaZ = Mathf.MoveTowards(thetaZ, 0f, dt * 0.5f);
                omegaX = omegaZ = 0f;
            }
            else
            {
                float damping = (definition ? definition.swayDamping : 0.25f) + AntiSwayAssist;
                Step(ref thetaX, ref omegaX, trolleyAccel, damping, dt);
                Step(ref thetaZ, ref omegaZ, gantryAccel, damping, dt);
            }

            if (swayPivot) swayPivot.localRotation = Quaternion.Euler(Mathf.Rad2Deg * thetaZ, 0f, -Mathf.Rad2Deg * thetaX);
            if (spreader) spreader.localPosition = new Vector3(0f, -RopeLength, 0f);
        }

        public void ResetSway() { thetaX = omegaX = thetaZ = omegaZ = 0f; }

        private void Step(ref float theta, ref float omega, float accel, float damping, float dt)
        {
            float alpha = -(G / RopeLength) * Mathf.Sin(theta) - damping * omega - accel / RopeLength;
            omega += alpha * dt; // semi-implicit Euler: stable at fixed step
            theta += omega * dt;
            theta = Mathf.Clamp(theta, -0.6f, 0.6f);
        }
    }
}
