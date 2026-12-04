using Games.WorldSystem;
using PortOps.Controllers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortOps.Worlds
{
    /// <summary>
    /// Root entity of a crane World prefab (Port-style IWorldEntity, same as VECTOR ChamberWorld).
    /// Initialize: seats the persistent XR rig in this crane's cabin (rig rides with trolley/gantry), starts the scenario.
    /// Deinit: records Abandoned if a run is still active, returns the rig to the Gameplay scene before the world is destroyed.
    /// </summary>
    public sealed class PortWorld : MonoBehaviour, IWorldEntity, IWorldInitState, IWorldDeinitState
    {
        [SerializeField] private CraneType craneType;
        [SerializeField] private Transform seat;
        [SerializeField] private ScenarioRunner runner;

        private Transform rig;
        private Scene rigHomeScene;

        public CraneType CraneType => craneType;

        public void Configure(CraneType type, Transform seatTransform, ScenarioRunner scenarioRunner)
        {
            craneType = type; seat = seatTransform; runner = scenarioRunner;
        }

        public void Initialize()
        {
            var origin = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin && seat)
            {
                rig = origin.transform;
                rigHomeScene = rig.gameObject.scene;
                rig.SetParent(seat, false);
                rig.localPosition = Vector3.zero;
                rig.localRotation = Quaternion.identity;
                StartCoroutine(SnapEyeToSeat(origin));
            }
            runner.Begin();
        }

        [SerializeField] private float seatedEyeHeight = 1.15f;

        /// <summary>
        /// Seated cabin: whatever the headset's tracking origin (floor or device), move the rig so the eye sits
        /// seatedEyeHeight above the seat and directly over it. Re-runs whenever the user recenters.
        /// </summary>
        private System.Collections.IEnumerator SnapEyeToSeat(Unity.XR.CoreUtils.XROrigin origin)
        {
            yield return null; yield return new WaitForSeconds(0.5f); // let tracking settle
            Snap(origin);
            var subsystems = new System.Collections.Generic.List<UnityEngine.XR.XRInputSubsystem>();
            UnityEngine.SubsystemManager.GetSubsystems(subsystems);
            foreach (var s in subsystems) s.trackingOriginUpdated += _ => Snap(origin);
        }

        public void RecenterSeat()
        {
            var origin = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin) Snap(origin);
        }

        private void Snap(Unity.XR.CoreUtils.XROrigin origin)
        {
            if (!origin || !seat || !rig || !origin.Camera) return;
            var cam = origin.Camera.transform.position;
            var want = seat.position + Vector3.up * seatedEyeHeight;
            rig.position += want - cam; // vertical + horizontal correction, keep yaw
        }

        public void Deinit()
        {
            if (runner && runner.Running) runner.Abandon();
            if (!rig) return;
            rig.SetParent(null, true);
            if (rigHomeScene.IsValid() && rigHomeScene.isLoaded) SceneManager.MoveGameObjectToScene(rig.gameObject, rigHomeScene);
            rig = null;
        }
    }
}
