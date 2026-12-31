using UISystem;

namespace PortOps.UI
{
    /// <summary>Shown while the app connects to the server. VRAuthManager shows and hides it.</summary>
    public sealed class LoadingPopup : Popup
    {
        public override void Hide()
        {
            base.Hide();
            Disable(); // UIAnimator hides a moment later, which would show two views at once
        }
    }
}
