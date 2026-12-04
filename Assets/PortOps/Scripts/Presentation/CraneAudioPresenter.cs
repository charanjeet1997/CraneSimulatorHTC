using PortOps.Assessment;
using PortOps.Controllers;
using PortOps.Managers;
using PortOps.Training;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Presentation
{
    /// <summary>
    /// Translates crane state into sound (architecture: motor volume/pitch driven by telemetry, not by the physics owner).
    /// Which cue each event uses comes from the AudioCueLibrary bindings.
    /// </summary>
    public sealed class CraneAudioPresenter : MonoBehaviour
    {
        [SerializeField] private CraneController crane;
        [SerializeField] private Transform motorAnchor;

        private AudioCuePlayer player;
        private AudioSource hoistLoop, trolleyLoop, gantryLoop, cabinLoop;
        private int lastStep = -1;
        private bool bound;

        public void Configure(CraneController c, Transform anchor) { crane = c; motorAnchor = anchor; }

        private void Start()
        {
            ServiceLocator.Current.IsExist(out player);
            if (!player || !crane) return;
            var at = motorAnchor ? motorAnchor : transform;
            hoistLoop = player.CreateLoop(AudioCue.MotorHoist, at);
            trolleyLoop = player.CreateLoop(AudioCue.MotorTrolley, at);
            gantryLoop = player.CreateLoop(AudioCue.MotorGantry, crane.transform);
            cabinLoop = player.CreateLoop(AudioCue.CabinAmbience, at);
            crane.Spreader.StateChanged += OnSpreader;
            Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Bind(this, OnDenied);
            Observers.Get<bool>(ObserverNameConstants.OnEmergencyStop)?.Bind(this, OnEStop);
            Observers.Get<MissionStepState>(ObserverNameConstants.OnMissionStep)?.Bind(this, OnStep);
            Observers.Get<SimulationEvent>(ObserverNameConstants.OnSimulationEvent)?.Bind(this, OnSimEvent);
            bound = true;
        }

        private void OnDestroy()
        {
            if (!bound) return;
            if (crane) crane.Spreader.StateChanged -= OnSpreader;
            Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Unbind(OnDenied);
            Observers.Get<bool>(ObserverNameConstants.OnEmergencyStop)?.Unbind(OnEStop);
            Observers.Get<MissionStepState>(ObserverNameConstants.OnMissionStep)?.Unbind(OnStep);
            Observers.Get<SimulationEvent>(ObserverNameConstants.OnSimulationEvent)?.Unbind(OnSimEvent);
        }

        private Vector3 SpreaderPos => crane.Spreader.transform.position;

        private void OnSpreader(SpreaderState s)
        {
            foreach (var b in player.Library.spreaderStateCues) if (b.state == s) player.Play(b.cue, SpreaderPos);
        }
        private void OnDenied(InterlockReason r) { if (r != InterlockReason.None) player.Play(player.Library.interlockDenied); }
        private void OnEStop(bool active) { if (active) player.Play(player.Library.emergencyStop); }
        private void OnStep(MissionStepState st)
        {
            if (st == null) return;
            if (st.Index > lastStep && lastStep >= 0) player.Play(player.Library.missionStepComplete);
            lastStep = st.Step == null ? -1 : st.Index;
        }
        private void OnSimEvent(SimulationEvent e) { if (e != null && e.type == SimEventTypes.JobCompleted) player.Play(player.Library.jobComplete); }

        private void Update()
        {
            if (!crane || !player) return;
            Drive(hoistLoop, crane.Hoist.Velocity, crane.Definition.hoist.maxSpeed);
            Drive(trolleyLoop, crane.Trolley.Velocity, crane.Definition.trolley.maxSpeed);
            Drive(gantryLoop, crane.Gantry.Velocity, crane.Definition.gantry.maxSpeed);
        }

        private void Drive(AudioSource s, float v, float max)
        {
            if (!s) return;
            float k = max > 0 ? Mathf.Clamp01(Mathf.Abs(v) / max) : 0f;
            var lib = player.Library;
            s.pitch = Mathf.Lerp(lib.motorPitch.x, lib.motorPitch.y, k);
            s.volume = Mathf.Lerp(lib.motorVolume.x, lib.motorVolume.y, k);
        }
    }
}
