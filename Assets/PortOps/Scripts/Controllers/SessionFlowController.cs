using System.Collections;
using Games.InternetService;
using Games.WorldSystem;
using PortOps.Managers;
using ServiceLocatorFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UISystem;

namespace PortOps.Controllers
{
    /// <summary>
    /// Lives in the persistent Gameplay scene (same pattern as VECTOR ChamberFlowController).
    /// Session = additive environment scene (geometry + baked lighting) + a crane World prefab created through WorldManager.
    /// Load: env (active, for its lighting) -> CreateWorld -> Init. Teardown: Deinit -> DestroyWorld -> unload env.
    /// </summary>
    public sealed class SessionFlowController : MonoBehaviour
    {
        [SerializeField] private CraneType editorCraneOverride = CraneType.STS;
        [SerializeField] private bool useOverrideWhenStartedDirectly = true;

        private CraneType loaded;
        private bool hasWorld;
        private static bool cameFromLobby;

        public bool Busy { get; private set; }

        public static void MarkFromLobby() => cameFromLobby = true;

        private void Awake() => ServiceLocator.Current.Register(this);

        private void OnDestroy()
        {
            StopWaitingForNetwork();
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<SessionFlowController>())
                ServiceLocator.Current.Unregister<SessionFlowController>();
        }

        [SerializeField] private bool redirectToLobbyWhenStartedDirectly = true;

        private void Start()
        {
            if (!cameFromLobby && redirectToLobbyWhenStartedDirectly) { BeginNetworkCheckedStartup(); return; } // app start: network check, then lobby
            if (!cameFromLobby && useOverrideWhenStartedDirectly) SessionContext.Current.Crane = editorCraneOverride; // pressing Play in Gameplay
            cameFromLobby = false;
            StartCoroutine(Load(SessionContext.Current.Crane));
        }

        // ------------------------------------------------------------ startup network check
        private bool waitingForNetwork, startupContinued;

        /// <summary>App start: continue to the lobby only once the network is reachable; otherwise show NoNetworkPopup and keep checking.</summary>
        #if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator CheckHeadsetConnection()
        {
            var eye = Camera.main ?? FindFirstObjectByType<Camera>();
            var panel = new GameObject("Crane startup", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.Image));
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eye;
            var rect = (RectTransform)panel.transform;
            if (eye) rect.SetParent(eye.transform, false);
            rect.localPosition = new Vector3(0, 0, 1.8f);
            rect.localScale = Vector3.one * .0014f;
            rect.sizeDelta = new Vector2(820, 240);
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.025f, .077f, .13f, 1);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UnityEngine.UI.Text Line(float y, int size, Color color)
            {
                var label = new GameObject("Status", typeof(RectTransform), typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
                label.rectTransform.SetParent(rect, false);
                label.rectTransform.sizeDelta = new Vector2(790, 110);
                label.rectTransform.anchoredPosition = new Vector2(0,y);
                label.font = font;
                label.fontSize = size;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = color;
                label.raycastTarget = false;
                return label;
            }
            Line(56, 36, new Color(.3f,.87f,.85f)).text = "CRANE SIMULATOR";
            var status = Line(-33, 30, Color.white);
            status.text = "Checking internet connection...";
            Debug.Log("[PortOps] Checking connectivity on headset. Camera: " + eye);
            yield return null;
            while (!startupContinued)
            {
                using (var req = UnityEngine.Networking.UnityWebRequest.Get("https://www.google.com/generate_204"))
                {
                    req.timeout = 6;
                    req.redirectLimit = 0;
                    yield return req.SendWebRequest();
                    if (req.responseCode == 204 && req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                    {
                        status.text = "Opening the port lobby...";
                        yield return null;
                        Debug.Log("[PortOps] Online. Opening PortLobby.");
                        ContinueStartup();
                        yield break;
                    }
                    Debug.LogWarning("[PortOps] Connection check: " + req.responseCode + " " + req.error);
                }
                status.text = "Please check your internet connection and try again.\nRetrying automatically...";
                yield return new WaitForSecondsRealtime(3);
            }
        }
        #endif

        private void BeginNetworkCheckedStartup()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(CheckHeadsetConnection());
#else
            var network = InternetServiceManager.EnsureInstance();
            if (network.currentInternetStatus == InternetStatus.Reachable) { ContinueStartup(); return; }
            InternetServiceManager.onInternetStatusChanged += OnNetworkStatusChanged;
            waitingForNetwork = true;
            if (network.currentInternetStatus == InternetStatus.NotReachable) SetNoNetworkPopup(true); // None = first check still running: no popup yet
#endif
        }

        private void OnNetworkStatusChanged(InternetStatus status)
        {
            if (status == InternetStatus.NotReachable) { SetNoNetworkPopup(true); return; }
            if (status != InternetStatus.Reachable) return;
            StopWaitingForNetwork();
            SetNoNetworkPopup(false);
            ContinueStartup();
        }

        private void ContinueStartup()
        {
            if (startupContinued) return; // never load the lobby twice
            startupContinued = true;
            SceneManager.LoadScene(SceneFlow.Lobby);
        }

        private void StopWaitingForNetwork()
        {
            if (!waitingForNetwork) return;
            InternetServiceManager.onInternetStatusChanged -= OnNetworkStatusChanged;
            waitingForNetwork = false;
        }

        private static void SetNoNetworkPopup(bool visible)
        {
            var views = ViewController.Instance;
            if (!views) { Debug.LogWarning("[PortOps] No ViewController in the scene: cannot show NoNetworkPopup"); return; }
            if (visible) views.ShowPopup(PopupName.NoNetworkPopup); else views.HidePopup(PopupName.NoNetworkPopup);
        }

        private void OnDisable() => StopWaitingForNetwork();

        public void Restart()
        {
            if (Busy) return;
            StartCoroutine(RestartRoutine());
        }

        public void ExitToLobby()
        {
            if (Busy) return;
            StartCoroutine(ExitRoutine());
        }

        private IEnumerator RestartRoutine()
        {
            yield return Teardown();
            yield return Load(SessionContext.Current.Crane);
        }

        private IEnumerator ExitRoutine()
        {
            yield return Teardown();
            SceneManager.LoadScene(SceneFlow.Lobby);
        }

        private IEnumerator Load(CraneType crane)
        {
            Busy = true;
            Time.timeScale = 1f;
            string env = SceneFlow.EnvFor(crane);
            var op = SceneManager.LoadSceneAsync(env, LoadSceneMode.Additive);
            while (!op.isDone) yield return null;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(env)); // skybox / fog / ambient / lightmaps
            LightProbes.TetrahedralizeAsync();
            DynamicGI.UpdateEnvironment();

            var worlds = WorldManager.Instance;
            worlds.CreateWorld(SceneFlow.WorldFor(crane)); // instantiated into the active env scene
            yield return null;                            // let World.Awake collect its entities
            worlds.ChangeWorldStateTo(0f, new WorldInitStateProvider(worlds.GetCurrentWorldEntity()));
            loaded = crane;
            hasWorld = true;
            Busy = false;
        }

        private IEnumerator Teardown()
        {
            Busy = true;
            var worlds = WorldManager.Instance;
            if (hasWorld && worlds && worlds.GetCurrentWorld())
            {
                worlds.ChangeWorldStateTo(0f, new WorldDeInitStateProvider(worlds.GetCurrentWorldEntity()));
                worlds.DestroyWorld(SceneFlow.WorldFor(loaded));
            }
            hasWorld = false;
            var s = SceneManager.GetSceneByName(SceneFlow.EnvFor(loaded));
            if (s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            Busy = false;
        }
    }
}
