using PortOps.Controllers;
using PortOps.Managers;
using ServiceLocatorFramework;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>Shown when the app opens again after it was closed during a session.</summary>
    public sealed class PauseScreen : UISystem.Screen
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button lobbyButton;

        public override void Awake()
        {
            base.Awake();
            resumeButton.onClick.AddListener(() => ViewController.Instance.ChangeScreen(ScreenName.TrainingScreen));
            lobbyButton.onClick.AddListener(SceneFlow.LoadLobby);
        }

        public override void Show()
        {
            ServiceLocator.Current.Get<SessionFlowController>().SetPaused(true);
            base.Show();
        }
    }
}
