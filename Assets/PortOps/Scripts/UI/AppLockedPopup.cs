using TMPro;
using UISystem;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>Shown while the app is not authorized or the server cannot be reached. VRAuthManager shows and hides it.</summary>
    public sealed class AppLockedPopup : Popup
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;

        public void SetText(string title, string message)
        {
            titleText.text = title;
            messageText.text = message;
        }
    }
}
