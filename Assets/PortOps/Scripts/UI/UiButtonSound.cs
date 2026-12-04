using PortOps.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PortOps.UI
{
    /// <summary>Click / hover cues for any uGUI button. Cues are data (serialized enum), not hard-coded clips.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField] private AudioCue clickCue = AudioCue.UiClick;
        [SerializeField] private AudioCue hoverCue = AudioCue.UiHover;

        private void Awake() => GetComponent<Button>().onClick.AddListener(() => AudioCuePlayer.PlayCue(clickCue));
        public void OnPointerEnter(PointerEventData e) { if (GetComponent<Button>().interactable) AudioCuePlayer.PlayCue(hoverCue); }
    }
}
