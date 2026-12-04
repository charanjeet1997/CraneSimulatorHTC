using System.Collections;
using PortOps.Assessment;
using PortOps.Controllers;
using PortOps.Managers;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Cargo
{
    /// <summary>
    /// Attached to a container dropped in mid-air.
    /// On physical impact, plays crash effects, shakes the cabin, triggers emergency stop, and fails the session.
    /// </summary>
    public sealed class ContainerImpactHandler : MonoBehaviour
    {
        private bool hasImpacted;
        private CraneController crane;
        private ScenarioRunner runner;

        public void Initialize(CraneController c, ScenarioRunner r)
        {
            crane = c;
            runner = r;
        }

        private void Start()
        {
            if (ServiceLocator.Current != null)
            {
                if (!crane) ServiceLocator.Current.IsExist(out crane);
                if (!runner) ServiceLocator.Current.IsExist(out runner);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasImpacted) return;
            hasImpacted = true;

            float impactSpeed = collision.relativeVelocity.magnitude;
            
            // Audio crash cue
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out AudioCuePlayer audio))
            {
                audio.Play(AudioCue.SpreaderContact);
                audio.Play(AudioCue.Alarm);
            }

            // Raise critical simulation event
            SimEvents.Raise(SimEventTypes.Collision, EventSeverity.Critical, 
                $"CATASTROPHIC FAILURE: Container dropped in mid-air! High velocity impact ({impactSpeed:F1} m/s).", impactSpeed);

            if (!crane && ServiceLocator.Current != null) ServiceLocator.Current.IsExist(out crane);
            if (!runner && ServiceLocator.Current != null) ServiceLocator.Current.IsExist(out runner);

            // Trigger emergency stop and alarm
            if (crane != null)
            {
                crane.EmergencyStop();
            }

            // Camera shake in cabin
            StartCoroutine(ShakeRigRoutine());

            // Fail the scenario
            if (runner != null)
            {
                runner.Fail("CRITICAL SAFETY VIOLATION: Suspended load dropped in mid-air!");
            }
        }

        private IEnumerator ShakeRigRoutine()
        {
            var rig = Camera.main ? Camera.main.transform.parent : null;
            if (rig == null) yield break;

            Vector3 origLocal = rig.localPosition;
            float elapsed = 0f;
            float duration = 0.8f;
            float magnitude = 0.35f;

            while (elapsed < duration)
            {
                float strength = (1f - (elapsed / duration)) * magnitude;
                rig.localPosition = origLocal + Random.insideUnitSphere * strength;
                elapsed += Time.deltaTime;
                yield return null;
            }
            rig.localPosition = origLocal;
        }
    }
}
