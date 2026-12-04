using PortOps.Controllers;
using PortOps.Data;
using PortOps.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>Diegetic console display (world-space canvas bolted to the cabin console). Reads view state; never moves the crane.</summary>
    public sealed class CabinStatusDisplay : MonoBehaviour
    {
        [SerializeField] private CraneController crane;
        [SerializeField] private ScenarioRunner runner;
        [SerializeField] private TMP_Text statusText, jobText, telemetryText, alertText;
        [SerializeField] private Image[] corners = new Image[4];

        private float alertUntil;

        public void Configure(CraneController c, ScenarioRunner r, TMP_Text status, TMP_Text job, TMP_Text tele, TMP_Text alert, Image[] lockImages)
        {
            crane = c; runner = r; statusText = status; jobText = job; telemetryText = tele; alertText = alert; corners = lockImages;
        }

        private void OnEnable() => Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Bind(this, OnDenied);
        private void OnDisable() => Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Unbind(OnDenied);

        private static UiTheme T => UiTheme.Current;

        private void OnDenied(InterlockReason r)
        {
            if (r == InterlockReason.None) return;
            alertText.text = UiText.Format("display.alertPrefix", InterlockText.For(r));
            alertText.color = r == InterlockReason.EmergencyStopActive ? T.critical : T.caution;
            alertUntil = Time.time + 3f;
        }

        private void Update()
        {
            if (!crane) return;
            bool visitor = SessionContext.Current.Mode == SessionMode.Explore;
            var sp = crane.Spreader;

            if (crane.Interlocks.EmergencyStopActive)
            {
                statusText.text = UiText.Get("display.estopStatus");
                statusText.color = T.critical;
                alertText.text = UiText.Get("display.estopAction");
                alertText.color = T.critical;
                alertUntil = Time.time + 0.2f;
            }
            else
            {
                statusText.text = InterlockText.For(sp.State, visitor);
                statusText.color = sp.State is SpreaderState.Locked or SpreaderState.Loaded ? T.ok
                    : sp.State is SpreaderState.SetDown or SpreaderState.Contact ? T.caution : T.neutral;
            }

            var job = runner ? runner.CurrentJob : null;
            string mode = UiText.Get("mode." + SessionContext.Current.Mode);
            jobText.text = job == null
                ? UiText.Format("display.noJob", crane.Definition.profileId, mode)
                : UiText.Format("display.job", crane.Definition.profileId, mode, job.Definition.jobId, runner.CurrentIndex + 1, runner.JobCount,
                    UiText.Get("jobState." + job.State), job.Definition.containerId, job.Definition.targetSlotId);

            telemetryText.text = visitor ? string.Empty : UiText.Format("display.telemetry",
                crane.Hoist.Position, Arrow(-crane.Hoist.Velocity), crane.Trolley.Position, Arrow(crane.Trolley.Velocity),
                crane.Interlocks.GantryUnlocked ? UiText.Format("display.gantryPos", crane.Gantry.Position) : UiText.Get("display.gantryParked"),
                crane.Sway.SwayDegrees);

            for (int i = 0; i < corners.Length; i++)
                if (corners[i]) corners[i].color = i < sp.LockedCorners ? T.ok : (sp.State == SpreaderState.Locking ? T.caution : T.inactive);

            if (Time.time > alertUntil) alertText.text = string.Empty;
        }

        private static string Arrow(float v) => UiText.Get(v > 0.02f ? "display.arrowUp" : v < -0.02f ? "display.arrowDown" : "display.arrowStop");
    }
}
