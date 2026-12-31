using UnityEngine.Networking;

namespace PortOps.VRAuth
{
    /// <summary>Asks the server whether this app may be used.</summary>
    public sealed class FetchVRAuthTask : ApiTask
    {
        public FetchVRAuthTask(ServerData serverData)
            : base("Checking VR authorization", serverData, EndPointName.VRAuth, UnityWebRequest.kHttpVerbGET)
        {
        }
    }
}
