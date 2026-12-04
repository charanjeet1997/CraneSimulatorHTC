using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Data
{
    [Serializable] public sealed class UiTextEntry { public string key; [TextArea(1, 4)] public string value; }

    /// <summary>
    /// All player-facing strings, by key (localization-ready: one table per language).
    /// Loaded from Resources/UiText. Values may contain string.Format placeholders {0} {1}.
    /// </summary>
    [CreateAssetMenu(menuName = "PORT OPS/UI Text Table", fileName = "UiText")]
    public sealed class UiTextTable : ScriptableObject
    {
        public List<UiTextEntry> entries = new List<UiTextEntry>();
        private Dictionary<string, string> map;

        public string Find(string key)
        {
            if (map == null) { map = new Dictionary<string, string>(); foreach (var e in entries) if (e != null && !string.IsNullOrEmpty(e.key)) map[e.key] = e.value; }
            return map.TryGetValue(key, out var v) ? v : null;
        }
        private void OnValidate() => map = null;
    }

}
