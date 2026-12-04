using System;
using System.Text;
using PortOps.Controllers;
using PortOps.Training;
using TMPro;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// Shows the active mission step. Holds no lesson content: everything comes from MissionDefinition data via MissionRunner.
    ///  • Front prompt: "STEP n OF N" + the step's doText (big, in front of the operator, below the window line)
    ///  • Arrow: bounces over the highlighted control
    ///  • Highlight: flashes that console button / joystick collar
    ///  • Markers: corner brackets on the job container or target (when the mission shows guidance)
    ///  • Side panel: step title, detail and a numbered progress row
    /// Priority rule (brief §8): an active E-stop overrides the lesson and points at RESET.
    /// </summary>
    public sealed class MissionGuidePresenter : MonoBehaviour
    {
        [Serializable] public struct Anchor { public MissionControl control; public Transform point; public ConsoleButton button; public JoystickVisual stick; }

        [SerializeField] private MissionRunner runner;
        [SerializeField] private CraneController crane;
        [SerializeField] private CraneInputReader input;
        [SerializeField] private TMP_Text prompt, panelTitle, panelBody, panelFooter;
        [SerializeField] private Transform arrow;
        [SerializeField] private ObjectiveMarker sourceMarker, targetMarker;
        [SerializeField] private Anchor[] anchors;

        public void Configure(MissionRunner r, CraneController c, CraneInputReader i, TMP_Text p, TMP_Text t, TMP_Text b, TMP_Text f, Transform arr, ObjectiveMarker src, ObjectiveMarker dst, Anchor[] a)
        { runner = r; crane = c; input = i; prompt = p; panelTitle = t; panelBody = b; panelFooter = f; arrow = arr; sourceMarker = src; targetMarker = dst; anchors = a; }

        private void Update()
        {
            if (!runner || !crane) return;
            var st = runner.Current;
            DrawFooter();

            if (crane.Interlocks.EmergencyStopActive)
            {
                Show("<color=#F2605C>EMERGENCY STOP ACTIVE</color> - let go of the sticks, then press <b>RESET</b>", MissionControl.Reset, MissionMarker.None, true);
                panelTitle.text = "EMERGENCY STOP"; panelBody.text = "All crane motion is halted.\n1. Release both sticks.\n2. Press RESET on the console.\nThe lesson continues afterwards.";
                return;
            }
            if (st == null || st.Mission == null) { Show("", MissionControl.None, MissionMarker.None, false); panelTitle.text = ""; panelBody.text = ""; return; }

            bool guide = st.Mission.showGuidance;
            if (st.Step == null)
            {
                Show(st.Job == null ? "All jobs done - see the report panel" : "Job complete - next job starting...", MissionControl.None, MissionMarker.None, guide);
                panelTitle.text = st.Mission.displayName; panelBody.text = "Job complete.";
                return;
            }

            var s = st.Step;
            Show($"<size=70%><color=#9AA3AD>STEP {st.Index + 1} OF {st.Count}</color></size>\n{st.Format(s.doText)}", s.highlight, s.marker, guide || s.highlight == MissionControl.Ack);
            panelTitle.text = $"{st.Mission.displayName}  -  STEP {st.Index + 1} OF {st.Count}";
            var sb = new StringBuilder();
            sb.AppendLine($"<size=120%><color=#2FD4E8><b>{st.Format(s.title)}</b></color></size>");
            if (guide && !string.IsNullOrEmpty(s.detail)) sb.AppendLine(st.Format(s.detail));
            sb.AppendLine();
            for (int i = 0; i < st.Count; i++)
                sb.Append(i < st.Index ? $"<color=#4CD27E>{i + 1}</color>  " : i == st.Index ? $"<color=#2FD4E8><b>[{i + 1}]</b></color>  " : $"<color=#4A5664>{i + 1}</color>  ");
            panelBody.text = sb.ToString();
        }

        private void Show(string text, MissionControl control, MissionMarker marker, bool guide)
        {
            if (prompt) prompt.text = text;
            Transform point = null;
            foreach (var a in anchors)
            {
                bool on = guide && a.control == control && control != MissionControl.None;
                if (a.button) a.button.Highlighted = on;
                if (a.stick) a.stick.Highlighted = on;
                if (on) point = a.point;
            }
            if (arrow)
            {
                arrow.gameObject.SetActive(point);
                if (point) arrow.position = point.position + Vector3.up * (0.16f + 0.03f * Mathf.Sin(Time.time * 5f));
            }
            var job = runner.Current?.Job;
            bool markers = guide && runner.Mission && runner.Mission.showGuidance && job != null;
            if (sourceMarker) { if (markers && marker == MissionMarker.Source) sourceMarker.Show(job.Container.transform, new Vector3(0, 2.62f, 0)); else sourceMarker.Hide(); }
            if (targetMarker) { if (markers && marker == MissionMarker.Target && job.Target) targetMarker.Show(job.Target.transform, new Vector3(0, 0.05f, 0)); else targetMarker.Hide(); }
        }

        private void DrawFooter()
        {
            if (!panelFooter || !input) return;
            var l = input.LastLeft; var r = input.LastRight;
            panelFooter.text = input.ControllersSeen
                ? $"<color=#6B7785>Controllers OK   L ({l.x:0.0},{l.y:0.0})   R ({r.x:0.0},{r.y:0.0})</color>"
                : "<color=#F2605C>No controller input detected - check both controllers are on and tracked</color>";
        }
    }
}
