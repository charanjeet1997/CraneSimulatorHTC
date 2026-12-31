using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// The lobby and onboarding panels as one UISystem screen. The panels keep their place in the scene and
    /// LobbyOnboarding still chooses between them; this only shows them, or hides them behind a popup.
    /// </summary>
    public sealed class MainMenuScreen : UISystem.Screen
    {
        [Tooltip("Canvases and scripts that are only on while the menu is open.")]
        [SerializeField] private Behaviour[] panels = System.Array.Empty<Behaviour>();

        public override void Enable()
        {
            base.Enable();
            SetPanels(true);
        }

        public override void Disable()
        {
            base.Disable();
            SetPanels(false);
        }

        private void SetPanels(bool visible)
        {
            foreach (Behaviour panel in panels) panel.enabled = visible;
        }
    }
}
