using Games.WorldSystem;
using ServiceLocatorFramework;
using UnityEngine.SceneManagement;
using PortOps.Controllers;

namespace PortOps.Managers
{
    /// <summary>
    /// Scene names. Lobby -> Gameplay (persistent: XR rig, managers, WorldManager).
    /// Gameplay loads an additive environment scene (static geometry + lighting) and a crane World prefab.
    /// </summary>
    public static class SceneFlow
    {
        public const string Lobby = "PortLobby";
        public const string Gameplay = "Gameplay";
        public const string StsEnv = "STS_Env";
        public const string RtgEnv = "RTG_Env";

        public static string EnvFor(CraneType c) => c == CraneType.STS ? StsEnv : RtgEnv;
        public static WorldName WorldFor(CraneType c) => c == CraneType.STS ? WorldName.StsTerminal : WorldName.RtgYard;

        public static void LoadLobby()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out SessionFlowController f)) { f.ExitToLobby(); return; }
            SceneManager.LoadScene(Lobby);
        }

        public static void LoadSession() => SceneManager.LoadScene(Gameplay);

        public static void Restart()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.IsExist(out SessionFlowController f)) { f.Restart(); return; }
            SceneManager.LoadScene(Gameplay);
        }
    }
}
