#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

namespace PortOps.Presentation
{
    // Align crane motion with the display cadence without filtering tracked head poses.
    public sealed class ViveTiming : MonoBehaviour
    {
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var owner = new GameObject("XR motion timing");
            DontDestroyOnLoad(owner);
            owner.AddComponent<ViveTiming>();
        }
        void Start() => InvokeRepeating(nameof(Sync), 0.2f, 4f);
        void Sync()
        {
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
            {
                if (!display.running || !display.TryGetDisplayRefreshRate(out float hz) || hz < 60 || hz > 120) continue;
                float interval = 1f / hz;
                if (Mathf.Abs(interval - Time.fixedDeltaTime) > .0001f)
                    Time.fixedDeltaTime = interval;
                return;
            }
        }
    }
}
#endif
