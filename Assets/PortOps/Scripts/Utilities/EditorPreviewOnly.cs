using UnityEngine;

namespace PortOps.Utilities
{
    /// <summary>
    /// Scene-view preview of an object that is spawned at runtime (e.g. the player crane).
    /// Visible while editing, removed as soon as play starts so it never doubles the real one.
    /// </summary>
    public sealed class EditorPreviewOnly : MonoBehaviour
    {
        private void Awake() => Destroy(gameObject);
    }
}
