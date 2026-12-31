using System;
using System.Collections.Generic;
using UnityEngine;

public enum ServerType
{
    Local,
    Live
}

public enum EndPointName
{
    CCTVData = 0,
    BroadcastAuth = 1,
    VTSVesselHydration = 2,
    Berth = 3,
    Vehicles = 4,
    Traffic = 5,
    VTSWeather = 6,
    VTSTide = 7,
    PlotDetail = 8,
    PortGPTChat = 9,
    TwinAlerts = 10,
    AnchorageNotifications = 11,

    // Twin authentication. APPEND ONLY — these values are serialized in ServerData.asset,
    // so inserting above this point would silently remap every existing endpoint.
    TwinAuthLogin = 12,
    TwinAuthTwoFactor = 13,
    TwinAuthMe = 14,
    TwinAuthLogout = 15,
    ContainerInventorySnapshot = 16,

    /// <summary>May this app be used? See VRAuthManager.</summary>
    VRAuth = 17
}

[Serializable]
public class EndPointData
{
    public EndPointName endPointName;
    [Tooltip("Path after the prefix, for example /vr/auth")]
    public string endPointUrl;
    public bool usePrefix = true;
}

[Serializable]
public class ServerConfig
{
    public ServerType serverType;
    [Tooltip("Base address, for example https://example.com")]
    public string url;
    [Tooltip("Sent as X-Access-Token.")]
    public string accessToken;
    [Tooltip("Sent as X-Secret-Key. Anything here can be read from a build.")]
    public string secretKey;
}

/// <summary>Server addresses, keys and endpoints of the REST API.</summary>
[CreateAssetMenu(menuName = "Data/ServerData", fileName = "ServerData")]
public class ServerData : ScriptableObject
{
    [Header("Servers")]
    [Tooltip("The server that is used.")]
    public ServerType serverType;
    public List<ServerConfig> serverConfigs = new List<ServerConfig>();

    [Header("Endpoints")]
    public string apiPrefix = "/api/v1";
    public List<EndPointData> endPointDatas = new List<EndPointData>();

    #region PUBLIC_METHODS
    public ServerConfig GetServerConfig() => serverConfigs.Find(config => config.serverType == serverType);

    /// <summary>Full address of the endpoint, or an empty string when the server or endpoint is not set up.</summary>
    public string PrepareUrl(EndPointName endPointName)
    {
        ServerConfig config = GetServerConfig();
        EndPointData endPoint = endPointDatas.Find(data => data.endPointName == endPointName);
        if (config == null || string.IsNullOrWhiteSpace(config.url) ||
            endPoint == null || string.IsNullOrWhiteSpace(endPoint.endPointUrl))
            return string.Empty;

        string prefix = endPoint.usePrefix ? NormalizePath(apiPrefix) : string.Empty;
        return config.url.Trim().TrimEnd('/') + prefix + NormalizePath(endPoint.endPointUrl);
    }
    #endregion

    #region PRIVATE_METHODS
    /// <summary>One slash in front and none at the end, however it was typed.</summary>
    private static string NormalizePath(string part)
    {
        part = (part ?? string.Empty).Trim().Trim('/');
        return part.Length == 0 ? string.Empty : "/" + part;
    }
    #endregion
}
