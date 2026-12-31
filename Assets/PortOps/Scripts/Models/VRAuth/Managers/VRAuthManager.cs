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
    /// Anything else than a clear yes closes it: a refusal, a failed call or an answer without the data.
    /// Placed in PortLobby and in Gameplay: each scene has its own XR rig and views. The last answer is carried between them.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // Start after ViewController, so an open app does not flash its loading popup
    public sealed class VRAuthManager : MonoBehaviour
    {
        private const string TaskId = "VRAuth";
        private const string NotAuthorizedTitle = "You are not authorized";
        private const string NotAuthorizedMessage = "The training is not available on this headset.";
        private const string NoConnectionTitle = "Can't connect to server";
        private const string NoConnectionMessage = "Please check the network connection of this headset.";

        [Tooltip("Seconds from an answer to the next check. An error popup stays this long before the app connects again.")]
        [SerializeField, Min(1f)] private float checkInterval = 10f;
        [Tooltip("After the start, the loading popup stays this long before a missing connection is reported.")]
        [SerializeField, Min(0f)] private float connectingSeconds = 8f;
        [Tooltip("When connecting again, the loading popup stays at least this long, so a fast answer does not make it flash.")]
        [SerializeField, Min(0.5f)] private float reconnectSeconds = 2f;

        [Header("Switched off without authorization")]
        [Tooltip("All hands, controllers and pointers below this object.")]
        [SerializeField] private Transform xrRig;
        [SerializeField] private GameObject locomotion;

        private static bool _lastAuthorized;
        private static bool _networkReached; // needed once, before the first screen opens

        private readonly List<XRBaseInteractor> _stoppedInteractors = new List<XRBaseInteractor>();
        private bool _locomotionWasActive;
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
                ShowOpenView();
            }
            else StopInteractions(); // closed until the first answer
            StartCoroutine(CheckRepeatedly());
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
                // An open app is checked in the background, without the loading popup.
                if (_answered && !Authorized)
                {
                    ViewController.Instance.ShowPopup(PopupName.LoadingPopup);
                    yield return new WaitForSecondsRealtime(reconnectSeconds);
                }
                if (!TaskManager.Instance.IsTaskExist(TaskId)) Check();
                while (TaskManager.Instance.IsTaskExist(TaskId)) yield return null;
                // Still connecting after the start: try again soon.
                yield return new WaitForSecondsRealtime(_answered ? checkInterval : reconnectSeconds);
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

        private void OnNetworkStatusChanged(InternetStatus status) => ShowOpenView();

        // Without authorization, the loading or locked popup stays.
        private void ShowOpenView()
        {
            if (!Authorized) return;

            InternetStatus status = InternetServiceManager.EnsureInstance().currentInternetStatus;
            if (status == InternetStatus.Reachable) _networkReached = true;

            if (_networkReached) ViewController.Instance.HidePopup();
            else ViewController.Instance.ShowPopup(status == InternetStatus.NotReachable
                ? PopupName.NoNetworkPopup
                : PopupName.LoadingPopup);
        }

        private void Open()
        {
            _lastProblem = null;
            _answered = true;
            if (Authorized) return;
            Authorized = _lastAuthorized = true;
            ShowOpenView();
            ResumeInteractions();
            Debug.Log("[VRAuthManager] Authorized.");
        }

        private void Close(string title, string message)
        {
            _answered = true;
            ViewController views = ViewController.Instance;
            // The session is paused first, so releasing a held lever does not move the crane.
            if (views.CurrentScreenName == ScreenName.TrainingScreen)
            {
                views.HidePopup(); // behind a popup, the pause screen would not open and not pause
                views.ChangeScreen(ScreenName.PauseScreen);
            }
            views.GetPopup<AppLockedPopup>(PopupName.AppLockedPopup).SetText(title, message);
            views.ShowPopup(PopupName.AppLockedPopup);
            if (!Authorized) return;
            Authorized = _lastAuthorized = false;
            StopInteractions();
            Debug.Log("[VRAuthManager] Not authorized.");
        }

        // The components are switched off, not their objects: the XR rig changes the objects itself.
        private void StopInteractions()
        {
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
