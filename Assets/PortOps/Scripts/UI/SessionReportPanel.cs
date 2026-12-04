using System.Text;
using PortOps;
using PortOps.Assessment;
using PortOps.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>
    /// AAA-grade VR operator report panel with modular visual cards,
    /// dynamic LED indicator, tinted outcome container, 4-pillar meters,
    /// telemetry flight recorder grid, and structured debrief.
    /// </summary>
    public sealed class SessionReportPanel : MonoBehaviour
    {
        [Header("Root & Casing")]
        [SerializeField] private GameObject root;
        [SerializeField] private UnityEngine.UI.Image accentBar;
        [SerializeField] private UnityEngine.UI.Image statusLed;

        [Header("Header")]
        [SerializeField] private TMP_Text headerText;

        [Header("Outcome & Hero Score")]
        [SerializeField] private UnityEngine.UI.Image outcomeCardBg;
        [SerializeField] private UnityEngine.UI.Image outcomeCardOutline;
        [SerializeField] private TMP_Text outcomeStatusText;
        [SerializeField] private TMP_Text overallScoreText;

        [Header("Rubric Pillars")]
        [SerializeField] private TMP_Text pillarsText;

        [Header("Telemetry Grid")]
        [SerializeField] private TMP_Text telemetryText;

        [Header("Debrief & Coaching")]
        [SerializeField] private TMP_Text coachingText;

        [Header("Fallback Text")]
        [SerializeField] private TMP_Text body;

        public void Configure(GameObject panelRoot, TMP_Text text) { root = panelRoot; body = text; }

        private void Awake() { if (root) root.SetActive(false); }

        public void Retry() => SceneFlow.Restart();
        public void Lobby() => SceneFlow.LoadLobby();
        private void OnEnable() => Observers.Get<SessionReport>(ObserverNameConstants.OnReportReady)?.Bind(this, Show);
        private void OnDisable() => Observers.Get<SessionReport>(ObserverNameConstants.OnReportReady)?.Unbind(Show);

        public void Show(SessionReport r)
        {
            if (root) root.SetActive(true);
            if (r == null) return;

            // Hide distracting cabin panels while viewing report
            if (transform.parent != null)
            {
                var coach = transform.parent.Find("CoachPanel");
                if (coach) coach.gameObject.SetActive(false);
                var prompt = transform.parent.Find("PromptPanel");
                if (prompt) prompt.gameObject.SetActive(false);
            }

            var e = r.evaluation;
            if (e == null) return;

            // Outcome Palette
            Color accentCol, bgCol, borderCol;
            string statusTitle, statusBadge, statusHex;

            switch (e.result)
            {
                case SessionResult.PassedPrototypeRubric:
                    accentCol = new Color(0.30f, 0.82f, 0.49f, 1f); // #4CD27E
                    bgCol     = new Color(0.03f, 0.16f, 0.10f, 0.95f);
                    borderCol = new Color(0.13f, 0.73f, 0.50f, 0.85f);
                    statusTitle = "QUALIFIED / PASSED";
                    statusBadge = "[ PASS ]";
                    statusHex   = "#4CD27E";
                    break;
                case SessionResult.NeedsPractice:
                    accentCol = new Color(0.98f, 0.75f, 0.14f, 1f); // #FBBF24
                    bgCol     = new Color(0.18f, 0.12f, 0.03f, 0.95f);
                    borderCol = new Color(0.96f, 0.62f, 0.07f, 0.85f);
                    statusTitle = "NEEDS PRACTICE";
                    statusBadge = "[ ATTN ]";
                    statusHex   = "#FBBF24";
                    break;
                case SessionResult.NotPassed:
                    accentCol = new Color(0.97f, 0.44f, 0.44f, 1f); // #F87171
                    bgCol     = new Color(0.20f, 0.04f, 0.06f, 0.95f);
                    borderCol = new Color(0.94f, 0.27f, 0.27f, 0.85f);
                    statusTitle = "MISSION FAILED";
                    statusBadge = "[ FAIL ]";
                    statusHex   = "#F87171";
                    break;
                default:
                    accentCol = new Color(0.58f, 0.64f, 0.72f, 1f); // #94A3B8
                    bgCol     = new Color(0.08f, 0.11f, 0.16f, 0.95f);
                    borderCol = new Color(0.40f, 0.47f, 0.56f, 0.85f);
                    statusTitle = "SESSION ABANDONED";
                    statusBadge = "[ ABORT ]";
                    statusHex   = "#94A3B8";
                    break;
            }

            if (accentBar != null) accentBar.color = accentCol;
            if (statusLed != null) statusLed.color = accentCol;
            if (outcomeCardBg != null) outcomeCardBg.color = bgCol;
            if (outcomeCardOutline != null) outcomeCardOutline.color = borderCol;

            string sessId = !string.IsNullOrEmpty(r.sessionId) && r.sessionId.Length >= 8 ? r.sessionId.Substring(0, 8) : "SIM";

            // Update Header Card
            if (headerText != null)
            {
                headerText.text = $"<size=18><b><color=#F1F5F9>PORT CRANE SIMULATOR</color></b></size>  <size=14><color=#475569>|</color>  <color=#94A3B8>SESSION EVALUATION</color></size>" +
                                  $"<pos=450><size=13><color=#38BDF8><b>[{r.craneProfileId ?? "STS"}]</b></color>  <color=#818CF8><b>[{r.scenarioId}]</b></color>  <color=#FBBF24><b>[{(r.mode ?? "ASSESSMENT").ToUpper()}]</b></color>  <color=#64748B>ID: {sessId}</color></size>";
            }

            // Update Outcome Card
            if (outcomeStatusText != null)
            {
                outcomeStatusText.text = $"<size=26><b><color={statusHex}>{statusBadge}  {statusTitle}</color></b></size>\n" +
                                         $"<size=14><color=#94A3B8>{e.resultReason}</color></size>";
            }

            if (overallScoreText != null)
            {
                string scoreCol = e.overall >= 80 ? "#4CD27E" : (e.overall >= 60 ? "#FBBF24" : "#F87171");
                overallScoreText.text = $"<align=center><size=40><b><color={scoreCol}>{e.overall}</color></b></size><size=16><color=#64748B>/100</color></size>\n" +
                                        $"<size=11><b><color=#475569>OVERALL SCORE</color></b></size></align>";
            }

            // Update Rubric Pillars
            if (pillarsText != null)
            {
                var sbP = new StringBuilder();
                sbP.AppendLine("<size=14><b><color=#38BDF8>•</color>   <color=#CBD5E1>ASSESSMENT RUBRIC PILLARS</color></b></size>");
                sbP.AppendLine($"<size=14><pos=0><color=#94A3B8>SAFETY</color><pos=140><b>{e.safety}</b>/100<pos=230>{Meter(e.safety)}" +
                               $"<pos=450><color=#94A3B8>ACCURACY</color><pos=590><b>{e.accuracy}</b>/100<pos=680>{Meter(e.accuracy)}</size>");
                sbP.AppendLine($"<size=14><pos=0><color=#94A3B8>LOAD CONTROL</color><pos=140><b>{e.loadControl}</b>/100<pos=230>{Meter(e.loadControl)}" +
                               $"<pos=450><color=#94A3B8>EFFICIENCY</color><pos=590><b>{e.efficiency}</b>/100<pos=680>{Meter(e.efficiency)}</size>");
                pillarsText.text = sbP.ToString();
            }

            // Update Telemetry Grid
            if (telemetryText != null)
            {
                var sbT = new StringBuilder();
                sbT.AppendLine("<size=14><b><color=#38BDF8>•</color>   <color=#CBD5E1>OPERATIONAL TELEMETRY & FLIGHT RECORDER</color></b></size>");
                sbT.AppendLine($"<size=14><pos=0><color=#64748B>CONTAINERS</color>  <b>{r.jobsCompleted}/{r.jobsRequired}</b>" +
                               $"<pos=290><color=#64748B>TOTAL TIME</color>  <b>{ReportBuilder.Time(r.durationSeconds)}</b>" +
                               $"<pos=580><color=#64748B>AVG CYCLE</color>  <b>{ReportBuilder.Time(r.averageCycleSeconds)}</b></size>");
                sbT.AppendLine($"<size=14><pos=0><color=#64748B>PEAK SWAY</color>  <b>{e.peakSwayDeg:0.0}°</b>" +
                               $"<pos=290><color=#64748B>PLACEMENT ERR</color>  <b>{e.meanPlacementErrorM:0.00} m</b>" +
                               $"<pos=580><color=#64748B>INCIDENTS</color>  <b>{e.collisions} Col | {e.estops} Stop</b></size>");
                telemetryText.text = sbT.ToString();
            }

            // Update Coaching Card
            if (coachingText != null)
            {
                var sbC = new StringBuilder();
                sbC.AppendLine("<size=14><b><color=#38BDF8>•</color>   <color=#38BDF8>OPERATOR DEBRIEF & RECOMMENDATIONS</color></b></size>");
                if (e.coaching != null && e.coaching.Count > 0)
                {
                    for (int i = 0; i < e.coaching.Count; i++)
                        sbC.AppendLine($"<size=14><color=#E2E8F0>• {e.coaching[i]}</color></size>");
                }
                else
                {
                    sbC.AppendLine("<size=14><color=#E2E8F0>• Clean and consistent crane control maintained throughout session.</color></size>");
                }
                coachingText.text = sbC.ToString();
            }

            // Fallback for body text if used
            if (body != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"<size=20><b><color=#F1F5F9>PORT CRANE SIMULATOR</color></b></size>   <size=14><color=#64748B>SESSION: {sessId}</color></size>");
                sb.AppendLine($"<size=14><color=#38BDF8><b>[{r.craneProfileId ?? "STS"}]</b></color>  <color=#818CF8><b>[{r.scenarioId}]</b></color>  <color=#FBBF24><b>[{(r.mode ?? "ASSESSMENT").ToUpper()}]</b></color>  <color=#94A3B8>ASSIST: <b>{(r.assistanceLevel ?? "STANDARD").ToUpper()}</b></color></size>");
                sb.AppendLine("<line-height=10>\n</line-height>");
                sb.AppendLine($"<size=28><b><color={statusHex}>{statusBadge}  {statusTitle}</color></b></size><pos=600><size=36><b>{e.overall}</b></size><size=20><color=#94A3B8>/100</color></size>");
                sb.AppendLine($"<size=15><color=#94A3B8>{e.resultReason}</color></size><pos=610><size=13><color=#64748B>OVERALL SCORE</color></size>");
                sb.AppendLine("<line-height=12>\n</line-height>");
                sb.AppendLine("<size=15><b><color=#CBD5E1>ASSESSMENT RUBRIC PILLARS</color></b></size>");
                sb.AppendLine($"<size=14><pos=0>SAFETY<pos=150>{e.safety}/100<pos=230>{Meter(e.safety)}<pos=440>ACCURACY<pos=590>{e.accuracy}/100<pos=670>{Meter(e.accuracy)}</size>");
                sb.AppendLine($"<size=14><pos=0>LOAD CONTROL<pos=150>{e.loadControl}/100<pos=230>{Meter(e.loadControl)}<pos=440>EFFICIENCY<pos=590>{e.efficiency}/100<pos=670>{Meter(e.efficiency)}</size>");
                sb.AppendLine("<line-height=12>\n</line-height>");
                sb.AppendLine("<size=15><b><color=#CBD5E1>OPERATIONAL TELEMETRY</color></b></size>");
                sb.AppendLine($"<size=14><pos=0><color=#94A3B8>Containers:</color> <b>{r.jobsCompleted}/{r.jobsRequired}</b><pos=290><color=#94A3B8>Total Time:</color> <b>{ReportBuilder.Time(r.durationSeconds)}</b><pos=580><color=#94A3B8>Avg Cycle:</color> <b>{ReportBuilder.Time(r.averageCycleSeconds)}</b></size>");
                sb.AppendLine($"<size=14><pos=0><color=#94A3B8>Peak Sway:</color> <b>{e.peakSwayDeg:0.0}°</b><pos=290><color=#94A3B8>Placement Err:</color> <b>{e.meanPlacementErrorM:0.00} m</b><pos=580><color=#94A3B8>Incidents:</color> <b>{e.collisions} Col | {e.estops} Stop</b></size>");
                sb.AppendLine("<line-height=12>\n</line-height>");
                sb.AppendLine("<size=15><b><color=#38BDF8>OPERATOR DEBRIEF & COACHING</color></b></size>");
                if (e.coaching != null && e.coaching.Count > 0)
                {
                    for (int i = 0; i < e.coaching.Count; i++) sb.AppendLine($"<size=14><color=#E2E8F0>• {e.coaching[i]}</color></size>");
                }
                sb.AppendLine("<line-height=12>\n</line-height>");
                sb.AppendLine($"<size=12><color=#64748B>PROTOTYPE EVALUATION RUBRIC v{r.scoringProfileVersion}.0 • META QUEST VR</color></size>");
                body.text = sb.ToString();
            }
        }

        private static string Meter(int score)
        {
            int filled = Mathf.Clamp(Mathf.RoundToInt(score / 10f), 0, 10);
            int empty = 10 - filled;
            string color = score >= 80 ? "#4CD27E" : (score >= 60 ? "#FBBF24" : "#F87171");
            return $"<color={color}>{new string('\u2588', filled)}</color><color=#334155>{new string('\u2591', empty)}</color>";
        }
    }
}
