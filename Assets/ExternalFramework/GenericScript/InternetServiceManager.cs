using System;
using System.Collections;
using System.Collections.Generic;
using BestHTTP;
using EventManagement;
using SimpleJSON;
using UnityEngine;

namespace Games.InternetService
{
    public enum InternetStatus
    {
        None,
        Reachable,
        NotReachable
    }
    public class InternetServiceManager : MonoBehaviour
    {
        #region EVENT&DELEGATES
        public delegate void InternetStatusChanged(InternetStatus status);
        public static event InternetStatusChanged onInternetStatusChanged;
        #endregion

        #region PUBLIC_VARS
        public static InternetServiceManager instance;
        public InternetStatus currentInternetStatus;
        [Tooltip("Optional address to test. Empty: only the network connection of the device is checked, and nothing is requested.")]
        public string connectionUrl;
        public bool manualConnection;
        [Tooltip("Seconds between checks. Never 0: the check loop would run every frame.")]
        public float internetCheckTimeInterval = DefaultCheckTimeInterval;
        #endregion

        #region PRIVATE_VARS
        private const float DefaultCheckTimeInterval = 1f;
        private const float MinimumCheckTimeInterval = 0.5f;
        
        #endregion
        
        #region UNITY_CALLBACKS
        private void Awake()
        {
            if (InternetServiceManager.instance != null)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            // DontDestroyOnLoad(gameObject);
            if (internetCheckTimeInterval <= 0f) internetCheckTimeInterval = DefaultCheckTimeInterval;
        }

        private void Start()
        {
            currentInternetStatus = InternetStatus.None;
            StartCoroutine(CheckForInternetConnectivity());
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        #endregion

        #region PRIVATE_METHODS
        #endregion

        #region PUBLIC_METHODS
        /// <summary>Returns the instance in the scene, or creates one on a new GameObject when none is placed.</summary>
        public static InternetServiceManager EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindFirstObjectByType<InternetServiceManager>();
            if (existing != null) return existing;
            return new GameObject(nameof(InternetServiceManager)).AddComponent<InternetServiceManager>();
        }
        #endregion
        
        #region InternetServicesRegion
        IEnumerator CheckForInternetConnectivity()
        {
            while (gameObject.activeInHierarchy)
            {
                if (manualConnection)
                {
                    onInternetStatusChanged?.Invoke(currentInternetStatus);
                }
                else if (Application.internetReachability == NetworkReachability.NotReachable)
                {
                    SetStatus(InternetStatus.NotReachable); // Wi-Fi is off: no need to wait for a request
                }
                else if (string.IsNullOrWhiteSpace(connectionUrl))
                {
                    SetStatus(InternetStatus.Reachable);
                }
                else
                {
                    StartCoroutine(GetService(connectionUrl));
                }
                // Realtime: the network is also checked while the game is paused.
                yield return new WaitForSecondsRealtime(Mathf.Max(MinimumCheckTimeInterval, internetCheckTimeInterval));
            }
        }
        IEnumerator GetService(string getURL)
        {
            HTTPRequest request = new HTTPRequest(new Uri(getURL), HTTPMethods.Get, OnRequestFinished);
            request.ConnectTimeout = TimeSpan.FromSeconds(5);
            request.Timeout = TimeSpan.FromSeconds(5); // a lost connection would otherwise answer much later
            request.DisableCache = true;
            request.Send();
            yield return StartCoroutine(request);
        }

        void OnRequestFinished(BestHTTP.HTTPRequest request, BestHTTP.HTTPResponse response)
        {
            bool reachable = response != null &&
                             ((response.StatusCode >= 200 && response.StatusCode < 300) || response.StatusCode == 304);
            SetStatus(reachable ? InternetStatus.Reachable : InternetStatus.NotReachable);
        }

        void SetStatus(InternetStatus status)
        {
            if (currentInternetStatus == status) return;
            currentInternetStatus = status;
            onInternetStatusChanged?.Invoke(status);
        }
        #endregion
    }
}

