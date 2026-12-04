using System;
using PortOps.Controllers;
using PortOps.Data;
using PortOps.Managers;
using TMPro;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// Drives the three HMI displays in the operator cab (hoist / trolley / spreader).
    /// Each screen: title, primary value, status line and a segment bar meter. Text from UiText, colours from UiTheme.
    /// </summary>
    public sealed class CabHmiScreens : MonoBehaviour
    {
        public enum Page { Hoist, Trolley, Spreader }

        [Serializable]
        public struct Screen
        {
            public Page page;
            public TMP_Text title, primary, status;
            public Renderer[] segments;
        }

        [SerializeField] private CraneController crane;
        [SerializeField] private Screen[] screens;
        [SerializeField, Range(1, 30)] private int refreshPerSecond = 10;

        private MaterialPropertyBlock mpb;
        private float next;
        private string deniedText; private float deniedUntil;

        public void Configure(CraneController c, Screen[] s) { crane = c; screens = s; }

        private static UiTheme T => UiTheme.Current;

        private void OnEnable() => Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Bind(this, OnDenied);
        private void OnDisable() => Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Unbind(OnDenied);

        private void OnDenied(InterlockReason r)
        {
            if (r == InterlockReason.None) return;
            deniedText = InterlockText.For(r);
            deniedUntil = Time.time + 3f;
            if (screens is { Length: 1 }) screens[0].page = Page.Spreader;   // single display: show the interlock message
        }

        /// <summary>HMI softkey: choose the page on a single-display cab (0 hoist, 1 trolley, 2 spreader).</summary>
        public void SelectPage(int page)
        {
            if (screens == null || screens.Length == 0) return;
            screens[0].page = (Page)Mathf.Clamp(page, 0, 2);
            next = 0f;
        }

        private void Update()
        {
            if (!crane || screens == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f / refreshPerSecond;
            mpb ??= new MaterialPropertyBlock();
            foreach (var s in screens) Draw(s);
        }

        private void Draw(Screen s)
        {
            bool off = !crane.PowerOn;
            bool estop = crane.Interlocks.EmergencyStopActive;
            float fill; Color barColor = T.ok;
            string key = "hmi." + s.page.ToString().ToLowerInvariant();

            if (s.title) s.title.text = UiText.Get(key + ".title");
            switch (s.page)
            {
                case Page.Hoist:
                {
                    var a = crane.Hoist; var d = crane.Definition.hoist;
                    fill = Mathf.InverseLerp(d.max, d.min, a.Position);            // rope out → bar empties as the load goes down
                    Set(s.primary, UiText.Format(key + ".primary", a.Position), T.neutral);
                    Set(s.status, UiText.Format(key + ".status", Mathf.Abs(a.Velocity), Dir(-a.Velocity, "hmi.dir.up", "hmi.dir.down")), T.neutral);
                    if (Mathf.Abs(a.Velocity) > d.maxSpeed * 0.8f) barColor = T.caution;
                    break;
                }
                case Page.Trolley:
                {
                    var a = crane.Trolley; var d = crane.Definition.trolley;
                    fill = Mathf.InverseLerp(d.min, d.max, a.Position);
                    Set(s.primary, UiText.Format(key + ".primary", a.Position), T.neutral);
                    Set(s.status, UiText.Format(key + ".status", Mathf.Abs(a.Velocity), Dir(a.Velocity, "hmi.dir.sea", "hmi.dir.land"), crane.Sway.SwayDegrees),
                        crane.Sway.SwayDegrees > crane.Definition.highSwayDegrees ? T.caution : T.neutral);
                    if (crane.Sway.SwayDegrees > crane.Definition.highSwayDegrees) barColor = T.caution;
                    break;
                }
                default:
                {
                    var sp = crane.Spreader;
                    fill = sp.LockedCorners / 4f;
                    var stateColor = sp.State is SpreaderState.Locked or SpreaderState.Loaded ? T.ok
                        : sp.State is SpreaderState.SetDown or SpreaderState.Contact or SpreaderState.Locking or SpreaderState.Unlocking ? T.caution : T.neutral;
                    Set(s.primary, InterlockText.For(sp.State, SessionContext.Current.Mode == SessionMode.Explore), stateColor);
                    bool denied = Time.time < deniedUntil;
                    Set(s.status, denied ? deniedText : UiText.Format(key + ".status", sp.LockedCorners, sp.Carried ? UiText.Get("hmi.load.on") : UiText.Get("hmi.load.off")),
                        denied ? T.caution : T.neutral);
                    barColor = sp.State == SpreaderState.Locking ? T.caution : T.ok;
                    break;
                }
            }

            if (estop) { Set(s.primary, UiText.Get("hmi.estop"), T.critical); barColor = T.critical; fill = 1f; }
            else if (off) { Set(s.primary, UiText.Get("hmi.off"), T.inactive); Set(s.status, UiText.Get("hmi.offHint"), T.inactive); fill = 0f; }

            if (s.segments == null) return;
            int lit = Mathf.RoundToInt(Mathf.Clamp01(fill) * s.segments.Length);
            for (int i = 0; i < s.segments.Length; i++)
            {
                var r = s.segments[i]; if (!r) continue;
                bool on = i < lit || (estop && Mathf.Repeat(Time.time * 2f, 1f) > 0.5f);
                var c = on ? barColor : T.inactive;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_EmissionColor", on ? c * 2f : Color.black);
                r.SetPropertyBlock(mpb);
            }
        }

        private static void Set(TMP_Text t, string text, Color c) { if (!t) return; t.text = text; t.color = c; }
        private static string Dir(float v, string pos, string neg) => UiText.Get(v > 0.02f ? pos : v < -0.02f ? neg : "hmi.dir.stop");
    }
}
