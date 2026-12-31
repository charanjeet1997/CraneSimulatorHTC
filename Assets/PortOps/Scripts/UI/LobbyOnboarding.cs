using PortOps.Controllers;
using PortOps.Training;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>
    /// Hands-on lobby onboarding. Plays an OnboardingDefinition: each page asks for ONE action
    /// (press the button, push a stick, press A/B), shows a live meter, says "Great!" and moves on by itself.
    /// First launch only (PlayerPrefs); "How to play" reopens it. No page text lives in code.
    /// </summary>
    public sealed class LobbyOnboarding : MonoBehaviour
    {
        private const string SeenKey = "PORTOPS_onboardingSeen";

        [SerializeField] private OnboardingDefinition definition;
        [SerializeField] private CraneInputReader input;
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject menu;
        [SerializeField] private TMP_Text title, body, pageLabel, meter;
        [SerializeField] private Button back, next;

        [SerializeField] private AudioCue successCue = AudioCue.Success;
        private int page;
        private bool nextPressed;
        private float doneAt = -1f;

        public void Configure(GameObject onboardingPanel, GameObject mainMenu, TMP_Text t, TMP_Text b, TMP_Text p, Button backButton, Button nextButton)
        { panel = onboardingPanel; menu = mainMenu; title = t; body = b; pageLabel = p; back = backButton; next = nextButton; }

        public void ConfigureData(OnboardingDefinition d, CraneInputReader i, TMP_Text meterText) { definition = d; input = i; meter = meterText; }

        private bool checking;
#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool onlineThisLaunch;

        private System.Collections.IEnumerator Start()
        {
            Debug.Log("[PortOps] PortLobby loaded");
            checking = !onlineThisLaunch;
            if (checking)
            {
                Open();
                title.text = "Crane Simulator";
                body.text = "Checking internet connection...";
                pageLabel.text = "STARTUP";
                if (meter) meter.text = "";
                foreach (var button in panel.GetComponentsInChildren<Button>(true)) button.interactable = false;
            }
            else ShowLobby();

            StartCoroutine(AlignAfterTracking());
            while (checking)
            {
                using (var request = UnityEngine.Networking.UnityWebRequest.Get("https://www.google.com/generate_204"))
                {
                    request.timeout = 6;
                    request.redirectLimit = 0;
                    yield return request.SendWebRequest();
                    if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success && request.responseCode == 204)
                    {
                        checking = false;
                        onlineThisLaunch = true;
                        foreach (var button in panel.GetComponentsInChildren<Button>(true)) button.interactable = true;
                        ShowLobby();
                        Debug.Log("[PortOps] Lobby ready");
                        yield break;
                    }
                    Debug.LogWarning("[PortOps] Connectivity check failed: " + request.responseCode + " " + request.error);
                }
                body.text = "Please check your internet connection and try again.\n\nRetrying automatically...";
                yield return new WaitForSecondsRealtime(3);
            }
        }
        private System.Collections.IEnumerator AlignAfterTracking()
        {
            // Align the two world-space panels once, after tracking starts.
            while (true)
            {
                yield return null;
                var eye = Camera.main;
                if (!eye) continue;
                var head = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
                bool tracked;
                if (!head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out tracked) || !tracked) continue;
                var facing = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
                if (facing.sqrMagnitude < .5f) facing = Vector3.forward;
                var center = eye.transform.position + facing * 1.8f - Vector3.up * .08f;
                transform.SetPositionAndRotation(center, Quaternion.LookRotation(facing));
                menu.transform.SetPositionAndRotation(center, transform.rotation);
                Debug.Log("[PortOps] Lobby positioned at " + center + " eye " + eye.transform.position);
                break;
            }
        }
#else
        private void Start() => ShowLobby();
#endif
        private void ShowLobby()
        {
            if (PlayerPrefs.GetInt(SeenKey, 0) == 0) Open(); else Close(false);
        }

        public void Open() { page = 0; doneAt = -1f; panel.SetActive(true); if (menu) menu.SetActive(false); }
        public void Next() => nextPressed = true;   // NEXT button: completes "PressNext" pages, otherwise skips the page
        public void Back() { if (page > 0) { page--; doneAt = -1f; } }
        public void Skip() { if (!checking) Close(true); }

        private void Close(bool remember)
        {
            if (remember) { PlayerPrefs.SetInt(SeenKey, 1); PlayerPrefs.Save(); }
            panel.SetActive(false);
            if (menu) menu.SetActive(true);
        }

        private void Update()
        {
            if (checking || !panel.activeSelf || definition == null || definition.pages.Count == 0) return;
            if (input) input.Poll();
            var p = definition.pages[page];

            bool requireNext = p.requirement == OnboardingRequirement.PressNext;
            if (doneAt < 0f && (OnboardingRules.IsDone(p.requirement, input, nextPressed) || (!requireNext && nextPressed)))
            {
                doneAt = Time.time;
                PortOps.Managers.AudioCuePlayer.PlayCue(requireNext ? AudioCue.UiClick : successCue);
            }
            nextPressed = false;

            bool done = doneAt >= 0f;
            title.text = p.title;
            body.text = done
                ? $"<size=140%><color=#4CD27E><b>{p.success}</b></color></size>"
                : $"{p.instruction}" + (string.IsNullOrEmpty(p.hint) ? "" : $"\n\n<size=75%><color=#9AA3AD>{p.hint}</color></size>");
            pageLabel.text = $"{page + 1} / {definition.pages.Count}";
            if (meter) meter.text = Meter(p.meter);
            back.interactable = page > 0;
            next.GetComponentInChildren<TMP_Text>().text = page == definition.pages.Count - 1 ? "LET'S GO" : requireNext ? "NEXT" : "SKIP STEP";

            // auto-advance shortly after the action is done (PressNext pages advance at once)
            if (done && (requireNext || Time.time - doneAt > 0.9f))
            {
                doneAt = -1f;
                if (page >= definition.pages.Count - 1) Close(true); else page++;
            }
        }

        private string Meter(OnboardingMeter m)
        {
            if (!input || m == OnboardingMeter.None) return "";
            if (m == OnboardingMeter.Buttons)
                return $"<b>A</b> {(input.LockHeld ? "<color=#4CD27E>PRESSED</color>" : "<color=#4A5664>-</color>")}      <b>B</b> {(input.UnlockHeld ? "<color=#F2B233>PRESSED</color>" : "<color=#4A5664>-</color>")}";
            float v = m == OnboardingMeter.LeftStick ? input.LastLeft.y : input.LastRight.y;
            int cells = 10, filled = Mathf.RoundToInt(Mathf.Abs(v) * cells);
            string bar = new string('|', filled) + new string('.', cells - filled);
            string label = m == OnboardingMeter.LeftStick ? "LEFT STICK" : "RIGHT STICK";
            return v >= 0
                ? $"{label}   back <color=#4A5664>..........</color> | <color=#2FD4E8>{bar}</color> forward"
                : $"{label}   back <color=#F2B233>{Reverse(bar)}</color> | <color=#4A5664>..........</color> forward";
        }

        private static string Reverse(string s) { var a = s.ToCharArray(); System.Array.Reverse(a); return new string(a); }
    }
}
