using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

/// <summary>
/// One REST call. Derive a task per endpoint, or use it directly.
/// A failed call also faults the task, so a SequencialTask or ParallelTask stops on it.
/// </summary>
public class ApiTask : TaskSystem.Task
{
    /// <summary>The server accepted the call. Payload: response body.</summary>
    public Action<string> onTaskCompleted = delegate { };
    /// <summary>Payload: HTTP status (0 when the server was not reached) and the reason. Not raised when the task is stopped.</summary>
    public Action<long, string> onTaskFailed = delegate { };

    private const int TimeoutSeconds = 10;

    private readonly ServerData _serverData;
    private readonly EndPointName _endPointName;
    private readonly string _method;
    private readonly string _jsonBody;
    private float _percentage;

    /// <param name="method">UnityWebRequest.kHttpVerbGET, kHttpVerbPOST, ...</param>
    public ApiTask(string taskDescription, ServerData serverData, EndPointName endPointName, string method,
        string jsonBody = null) : base(taskDescription)
    {
        _serverData = serverData;
        _endPointName = endPointName;
        _method = method;
        _jsonBody = jsonBody;
    }

    public override async Task<float> TaskAction(CancellationToken cancellationToken)
    {
        _percentage = 0f;
        if (_serverData == null) throw Fail(0, "ServerData is not assigned.");
        string url = _serverData.PrepareUrl(_endPointName);
        if (url.Length == 0) throw Fail(0, $"{_endPointName} is not set up in ServerData.");

        UnityWebRequest newRequest;
        try
        {
            newRequest = CreateRequest(url);
        }
        catch (Exception exception)
        {
            // A malformed address or header. Only the type: the message can contain a key.
            throw Fail(0, $"The request could not be created ({exception.GetType().Name}).");
        }

        string response;
        using (UnityWebRequest request = newRequest)
        {
            UnityWebRequestAsyncOperation operation;
            try
            {
                operation = request.SendWebRequest();
            }
            catch (InvalidOperationException exception)
            {
                // Unity refuses http:// addresses unless the Player Settings allow them.
                throw Fail(0, exception.Message);
            }

            while (!operation.isDone)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    request.Abort();
                    cancellationToken.ThrowIfCancellationRequested();
                }
                _percentage = operation.progress;
                await System.Threading.Tasks.Task.Yield();
            }

            // Stopped in the same frame as the answer arrived: the caller is no longer interested.
            cancellationToken.ThrowIfCancellationRequested();

            if (request.result != UnityWebRequest.Result.Success)
                throw Fail(request.responseCode, request.error); // not the body: a debug page can repeat the request headers with the keys

            response = request.downloadHandler.text;
        }

        _percentage = 1f;
        onTaskCompleted(response);
        return 1f;
    }

    public override float GetPercentage() => _percentage;

    private UnityWebRequest CreateRequest(string url)
    {
        var request = new UnityWebRequest(url, _method)
        {
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = TimeoutSeconds
        };
        request.SetRequestHeader("Accept", "application/json");

        if (_jsonBody != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(_jsonBody));
            request.SetRequestHeader("Content-Type", "application/json");
        }

        ServerConfig config = _serverData.GetServerConfig();
        if (!string.IsNullOrEmpty(config.accessToken)) request.SetRequestHeader("X-Access-Token", config.accessToken);
        if (!string.IsNullOrEmpty(config.secretKey)) request.SetRequestHeader("X-Secret-Key", config.secretKey);
        return request;
    }

    private Exception Fail(long statusCode, string reason)
    {
        cancellationDescription = reason;
        onTaskFailed(statusCode, reason);
        return new Exception(reason);
    }
}
