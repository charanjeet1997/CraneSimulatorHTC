using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Data
{
    /// <summary>Static access: UiText.Get("interlock.NotAligned"). Missing keys return "[key]" so gaps are visible.</summary>
    public static class UiText
    {
        private static UiTextTable table;
        private static UiTextTable Table => table ? table : (table = Resources.Load<UiTextTable>("UiText"));

        public static string Get(string key) => Table ? Table.Find(key) ?? $"[{key}]" : $"[{key}]";
        public static string Format(string key, params object[] args) { var f = Get(key); try { return string.Format(f, args); } catch (FormatException) { return f; } }
    }

}
