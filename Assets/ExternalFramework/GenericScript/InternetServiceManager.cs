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
        public string connectionUrl = DefaultConnectionUrl;
        public bool manualConnection;
        [Tooltip("Seconds between checks. Never 0: the check loop would run every frame.")]
        public float internetCheckTimeInterval = DefaultCheckTimeInterval;
        #endregion

        #region PRIVATE_VARS
        private const string DefaultConnectionUrl = "https://www.google.com";
        private const float DefaultCheckTimeInterval = 3f;
        private const float MinimumCheckTimeInterval = 0.5f;
        WaitForSeconds ticks;
        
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
            if (string.IsNullOrWhiteSpace(connectionUrl)) connectionUrl = DefaultConnectionUrl;
            if (internetCheckTimeInterval <= 0f) internetCheckTimeInterval = DefaultCheckTimeInterval;
        }

        private void Start()
        {
            ticks = new WaitForSeconds(Mathf.Max(MinimumCheckTimeInterval, internetCheckTimeInterval));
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
                else
                {
                    StartCoroutine(GetService(connectionUrl));
                }
                yield return ticks;
            }
        }
        IEnumerator GetService(string getURL)
        {
            HTTPRequest request = new HTTPRequest(new Uri(getURL), HTTPMethods.Get, OnRequestFinished);
            request.ConnectTimeout = TimeSpan.FromSeconds(5);
            request.Send();
            yield return StartCoroutine(request);
        }

        void OnRequestFinished(BestHTTP.HTTPRequest request, BestHTTP.HTTPResponse response)
        {
            if (response != null)
            {
                if ((response.StatusCode >= 200 && response.StatusCode < 300) || response.StatusCode == 304)
                {
                    if(currentInternetStatus!=InternetStatus.Reachable)
                    {
                        currentInternetStatus = InternetStatus.Reachable;
                        onInternetStatusChanged?.Invoke(currentInternetStatus);
                    }
                }
                else
                {
                    if(currentInternetStatus!=InternetStatus.NotReachable)
                    {
                        currentInternetStatus = InternetStatus.NotReachable;
                        onInternetStatusChanged?.Invoke(currentInternetStatus);
                    }
                    
                }
            }
            else
            {
                if(currentInternetStatus!=InternetStatus.NotReachable)
                    {
                        currentInternetStatus = InternetStatus.NotReachable;
                        onInternetStatusChanged?.Invoke(currentInternetStatus);
                    }
            }
        }
        #endregion
    }
}

