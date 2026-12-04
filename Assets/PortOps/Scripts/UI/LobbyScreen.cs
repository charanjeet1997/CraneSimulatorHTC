using PortOps.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>
    /// Port overlook lobby: Quick Start (Explore, 1 job) or Choose crane -> mode -> scenario -> Start.
    /// Assessment states its terms up front: "Assistance off · Actions logged · Safety gates enabled".
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button[] craneButtons = new Button[2];   // STS, RTG
        [SerializeField] private Button[] modeButtons = new Button[3];    // Explore, Learn, Assessment
        [SerializeField] private Button[] scenarioButtons = new Button[2];// 01, 02

        private static readonly Color Selected = new Color32(242, 178, 51, 255), Normal = new Color32(40, 52, 70, 255);
        private int scenarioIndex;

        public void Configure(TMP_Text summary, Button[] cranes, Button[] modes, Button[] scenarios)
        {
            summaryText = summary; craneButtons = cranes; modeButtons = modes; scenarioButtons = scenarios;
        }

        private void Start()
        {
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount = 0;
            Refresh();
        }

        public void QuickStart()
        {
            var c = SessionContext.Current;
            c.Mode = SessionMode.Explore; c.Crane = CraneType.STS; c.ScenarioId = "STS-01";
            StartSession();
        }

        public void SelectCrane(int i) { SessionContext.Current.Crane = (CraneType)i; Refresh(); }

        public void SelectMode(int i)
        {
            SessionContext.Current.Mode = (SessionMode)i;
            if (SessionContext.Current.Mode == SessionMode.Explore) scenarioIndex = 0; // 02 is Learn/Assessment only
            Refresh();
        }

        public void SelectScenario(int i)
        {
            if (i == 1 && SessionContext.Current.Mode == SessionMode.Explore) return;
            scenarioIndex = i; Refresh();
        }

        public void StartSession()
        {
            Controllers.SessionFlowController.MarkFromLobby();
            SceneFlow.LoadSession();
        }

        private void Refresh()
        {
            var c = SessionContext.Current;
            c.ScenarioId = $"{c.Crane}-0{scenarioIndex + 1}";
            Paint(craneButtons, (int)c.Crane);
            Paint(modeButtons, (int)c.Mode);
            Paint(scenarioButtons, scenarioIndex);
            if (scenarioButtons.Length > 1 && scenarioButtons[1]) scenarioButtons[1].interactable = c.Mode != SessionMode.Explore;

            string terms = c.Mode switch
            {
                SessionMode.Explore => "Guided prompts · Highlighted targets · Not an operator qualification",
                SessionMode.Learn => "Step-by-step guidance · Retries allowed · Detailed feedback",
                _ => "<b>Assistance off · Actions logged · Safety gates enabled</b>\nResults use a prototype rubric, not certification."
            };
            string desc = c.Crane == CraneType.STS ? "STS — Ship-to-Shore: move containers between vessel and quay" : "RTG — Rubber-Tyred Gantry: move and stack containers in the yard";
            summaryText.text = $"{desc}\nScenario {c.ScenarioId}   Mode: {c.Mode.ToString().ToUpperInvariant()}\n{terms}";
        }

        private static void Paint(Button[] buttons, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i]) buttons[i].image.color = i == selected ? Selected : Normal;
        }
    }
}
