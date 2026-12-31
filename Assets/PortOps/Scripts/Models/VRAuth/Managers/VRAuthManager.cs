using System.Collections;
using System.Collections.Generic;
using Games.InternetService;
using Newtonsoft.Json;
using PortOps.UI;
using ServiceLocatorFramework;
using TaskSystem;
using UISystem;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PortOps.VRAuth
{
    /// <summary>
    /// Opens the app only while the server authorizes it. Asks again on an interval, so it also closes during a session.
    /// Anything else than a clear yes locks it: a refusal, a failed call or an answer without the data.
    /// A locked app, and one without a network, closes itself after a short warning.
    /// Placed in PortLobby and in Gameplay: each scene has its own XR rig and views. The last answer is carried between them.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // Start after ViewController, so an open app does not flash its loading popup
    public sealed class VRAuthManager : MonoBehaviour
    {
        private const string TaskId = "VRAuth";
        private const string NotAuthorizedTitle = "You are not authorized";
        private const string NotAuthorizedMessage = "The app will close. The training is not available on this headset.";
        private const string NoConnectionTitle = "Can't connect to server";
        private const string NoConnectionMessage = "The app will close. Please check the network connection of this headset.";

        private const float MaxFrameSeconds = 0.1f;
#if UNITY_ANDROID && !UNITY_EDITOR
        private const int ForcedQuitMilliseconds = 3000;
#endif

        [Tooltip("Seconds between the checks in the background while the app is open.")]
        [SerializeField, Min(1f)] private float checkInterval = 10f;
        [Tooltip("After the start, the loading popup stays this long before a missing connection is reported.")]
        [SerializeField, Min(0f)] private float connectingSeconds = 8f;
        [Tooltip("Seconds between the checks while the app connects or is about to close.")]
        [SerializeField, Min(0.5f)] private float reconnectSeconds = 2f;

        [Tooltip("Without authorization or a connection, the popup stays this long and then the app closes. It continues when both return in time.")]
        [SerializeField, Min(0f)] private float quitSeconds = 10f;

        [Header("Switched off without authorization")]
        [Tooltip("All hands, controllers and pointers below this object.")]
        [SerializeField] private Transform xrRig;
        [SerializeField] private GameObject locomotion;

        private static bool _lastAuthorized;
        private static bool _networkReached; // needed once, before the first screen opens

        private readonly List<XRBaseInteractor> _stoppedInteractors = new List<XRBaseInteractor>();
        private bool _locomotionWasActive;
        private bool _interactionsStopped;
        private PopupName _lockPopup = PopupName.LoadingPopup; // shown while not authorized
        private bool _networkLost;
        private Coroutine _checks;
        private Coroutine _quitCountdown; // runs while the app is locked or the network is lost
        private string _lastProblem;
        private float _startTime;
        private bool _answered;

        public bool Authorized { get; private set; }

        #region UNITY_LIFECYCLE
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastAuthorized = false;
            _networkReached = false;
        }

        private void Awake()
        {
            ServiceLocator.Current.Register(this);
        }

        private void Start()
        {
            InternetServiceManager.EnsureInstance();
            InternetServiceManager.onInternetStatusChanged += OnNetworkStatusChanged;
            _startTime = Time.realtimeSinceStartup;

            if (_lastAuthorized)
            {
                // Opened in the previous scene. The first check below confirms it in the background.
                _answered = true;
                Authorized = true;
            }
            // Closed until the first answer. The first network check can already be done.
            OnNetworkStatusChanged(InternetServiceManager.EnsureInstance().currentInternetStatus);
            _checks = StartCoroutine(CheckRepeatedly());
        }

        private void OnDestroy()
        {
            InternetServiceManager.onInternetStatusChanged -= OnNetworkStatusChanged;
            ServiceLocator.Current.Unregister<VRAuthManager>();
        }
        #endregion

        #region PRIVATE_METHODS
        private IEnumerator CheckRepeatedly()
        {
            yield return null; // TaskManager is ready after its Start
            while (true)
            {
                if (!TaskManager.Instance.IsTaskExist(TaskId)) Check();
                while (TaskManager.Instance.IsTaskExist(TaskId)) yield return null;
                // Still connecting after the start, or about to close: try again soon.
                bool open = Authorized && _quitCountdown == null;
                yield return new WaitForSecondsRealtime(open ? checkInterval : reconnectSeconds);
            }
        }

        private void Check()
        {
#if UNITY_EDITOR
            if (Mock != MockAnswer.RealServer)
            {
                AnswerMock();
                return;
            }
#endif
            var task = new FetchVRAuthTask(ServiceLocator.Current.Get<WebServiceManager>().ServerData);
            task.onTaskCompleted += OnAnswered;
            task.onTaskFailed += OnFailed;
            TaskManager.Instance.AddTask(TaskId, task);
        }

        private void OnAnswered(string json)
        {
            VRAuthResponse response = null;
            try
            {
                response = JsonConvert.DeserializeObject<VRAuthResponse>(json);
            }
            catch (JsonException exception)
            {
                Report("Unexpected answer: " + exception.Message);
            }

            if (response != null && response.Authorized) Open();
            else Close(NotAuthorizedTitle, NotAuthorizedMessage);
        }

        private void OnFailed(long statusCode, string reason)
        {
            Report($"HTTP {statusCode}: {reason}");
            if (statusCode != 0)
            {
                Close(NotAuthorizedTitle, NotAuthorizedMessage);
                return;
            }

            bool connecting = !_answered && Time.realtimeSinceStartup - _startTime < connectingSeconds;
            if (!connecting) Close(NoConnectionTitle, NoConnectionMessage);
        }

        private void OnNetworkStatusChanged(InternetStatus status)
        {
            if (status == InternetStatus.Reachable) _networkReached = true;
            _networkLost = status == InternetStatus.NotReachable;
            if (_networkLost) PauseTraining();
            Refresh();
        }

        private IEnumerator QuitAfterWarning()
        {
            // Counted per frame: the time a headset sleeps must not use up the warning.
            for (float shown = 0f; shown < quitSeconds; shown += Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds))
                yield return null;
            Debug.LogWarning("[VRAuthManager] No authorization or connection. The app closes.");

            // Final from here. A request that is still open would delay the quit; it is aborted in the next frame.
            InternetServiceManager.onInternetStatusChanged -= OnNetworkStatusChanged;
            StopCoroutine(_checks);
            if (TaskManager.Instance.IsTaskExist(TaskId)) TaskManager.Instance.RemoveTask(TaskId);
            yield return null;
            yield return null;
            Quit();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
#if UNITY_ANDROID
            EndProcessLater();
#endif
            Application.Quit();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Shutting down the XR session can hang and would leave the trainee in a frozen view.
        /// On its own thread, because the main thread is the one that hangs. A normal quit ends the process before.
        /// </summary>
        private static void EndProcessLater()
        {
            var thread = new System.Threading.Thread(() =>
            {
                System.Threading.Thread.Sleep(ForcedQuitMilliseconds);
                AndroidJNI.AttachCurrentThread();
                using (var process = new AndroidJavaClass("android.os.Process"))
                    process.CallStatic("killProcess", process.CallStatic<int>("myPid"));
            });
            thread.IsBackground = true; // must not keep a normal quit waiting
            thread.Start();
        }
#endif

        /// <summary>Shows the view and switches the interactions that belong to the current state.</summary>
        private void Refresh()
        {
            bool mustClose = _networkLost || (_answered && !Authorized);
            if (mustClose && _quitCountdown == null) _quitCountdown = StartCoroutine(QuitAfterWarning());
            else if (!mustClose && _quitCountdown != null)
            {
                StopCoroutine(_quitCountdown);
                _quitCountdown = null;
            }

            ViewController views = ViewController.Instance;
            bool open = false;
            if (_networkLost) views.ShowPopup(PopupName.NoNetworkPopup);
            else if (!Authorized) views.ShowPopup(_lockPopup);
            else if (!_networkReached) views.ShowPopup(PopupName.LoadingPopup);
            else
            {
                views.HidePopup();
                open = true;
            }

            if (open) ResumeInteractions();
            else StopInteractions();
        }

        private static void PauseTraining()
        {
            ViewController views = ViewController.Instance;
            if (views.CurrentScreenName != ScreenName.TrainingScreen) return;
            views.HidePopup(); // behind a popup, the pause screen would not open and not pause
            views.ChangeScreen(ScreenName.PauseScreen);
        }

        private void Open()
        {
            _lastProblem = null;
            _answered = true;
            if (Authorized) return;
            Authorized = _lastAuthorized = true;
            Refresh();
            Debug.Log("[VRAuthManager] Authorized.");
        }

        private void Close(string title, string message)
        {
            _answered = true;
            if (Authorized) Debug.Log("[VRAuthManager] Not authorized.");
            Authorized = _lastAuthorized = false;
            PauseTraining(); // first, so releasing a held lever does not move the crane
            ViewController.Instance.GetPopup<AppLockedPopup>(PopupName.AppLockedPopup).SetText(title, message);
            _lockPopup = PopupName.AppLockedPopup;
            Refresh();
        }

        // The components are switched off, not their objects: the XR rig changes the objects itself.
        private void StopInteractions()
        {
            if (_interactionsStopped) return;
            _interactionsStopped = true;
            foreach (XRBaseInteractor interactor in xrRig.GetComponentsInChildren<XRBaseInteractor>(true))
            {
                if (!interactor.enabled) continue;
                interactor.enabled = false;
                _stoppedInteractors.Add(interactor);
            }
            _locomotionWasActive = locomotion.activeSelf;
            locomotion.SetActive(false);
        }

        // Only what was on before: locomotion is off in this project, because the thumbsticks drive the crane.
        private void ResumeInteractions()
        {
            if (!_interactionsStopped) return;
            _interactionsStopped = false;
            foreach (XRBaseInteractor interactor in _stoppedInteractors)
                interactor.enabled = true;
            _stoppedInteractors.Clear();
            locomotion.SetActive(_locomotionWasActive);
        }

        // The same problem would otherwise fill the log on every check.
        private void Report(string problem)
        {
            if (problem == _lastProblem) return;
            _lastProblem = problem;
            Debug.LogWarning("[VRAuthManager] " + problem);
        }
        #endregion

#if UNITY_EDITOR
        #region EDITOR_MOCK
        public enum MockAnswer
        {
            RealServer,
            Authorized,
            NotAuthorized,
            ServerError,
            InvalidData,
            CannotConnect
        }

        private const string MockKey = "PortOps.VRAuthMock";

        /// <summary>Replaces the server in the Editor. Kept until the Editor closes, and never saved in the scene.</summary>
        public static MockAnswer Mock
        {
            get => (MockAnswer)UnityEditor.SessionState.GetInt(MockKey, (int)MockAnswer.RealServer);
            private set => UnityEditor.SessionState.SetInt(MockKey, (int)value);
        }

        /// <summary>In Play Mode the new answer arrives at once instead of with the next check.</summary>
        public void SetMock(MockAnswer answer)
        {
            Mock = answer;
            if (!Application.isPlaying) return;
            // An answer that is still on its way would replace the new one.
            if (TaskManager.Instance.IsTaskExist(TaskId)) TaskManager.Instance.RemoveTask(TaskId);
            Check();
        }

        // Enters where the answer of the real server does, so everything after it is tested.
        private void AnswerMock()
        {
            switch (Mock)
            {
                case MockAnswer.Authorized: OnAnswered("{\"authorized\":true}"); break;
                case MockAnswer.NotAuthorized: OnAnswered("{\"authorized\":false}"); break;
                case MockAnswer.ServerError: OnFailed(500, "Mocked server error"); break;
                case MockAnswer.InvalidData: OnAnswered("{}"); break;
                case MockAnswer.CannotConnect: OnFailed(0, "Mocked connection failure"); break;
            }
        }
        #endregion
#endif
    }
}
