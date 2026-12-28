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
        private void BeginNetworkCheckedStartup()
        {
            var network = InternetServiceManager.EnsureInstance();
            if (network.currentInternetStatus == InternetStatus.Reachable) { ContinueStartup(); return; }
            InternetServiceManager.onInternetStatusChanged += OnNetworkStatusChanged;
            waitingForNetwork = true;
            if (network.currentInternetStatus == InternetStatus.NotReachable) SetNoNetworkPopup(true); // None = first check still running: no popup yet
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
