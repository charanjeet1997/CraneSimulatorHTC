using ServiceLocatorFramework;
using UnityEngine;

/// <summary>Gives the rest of the project access to the ServerData asset.</summary>
[DisallowMultipleComponent]
public class WebServiceManager : MonoBehaviour
{
    [Header("Data Source")]
    [SerializeField] private ServerData webServiceData;

    public ServerData ServerData => webServiceData;

    #region UNITY_LIFECYCLE
    private void Awake()
    {
        ServiceLocator.Current.Register(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Current.Unregister<WebServiceManager>();
    }
    #endregion
}
