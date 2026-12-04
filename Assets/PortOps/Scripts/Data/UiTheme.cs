using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortOps.Data
{
    /// <summary>Colours used by UI/HUD, as data. Loaded from Resources/UiTheme.</summary>
    [CreateAssetMenu(menuName = "PORT OPS/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        public Color ok = new Color32(76, 210, 126, 255);
        public Color caution = new Color32(242, 178, 51, 255);
        public Color critical = new Color32(242, 96, 92, 255);
        public Color info = new Color32(47, 212, 232, 255);
        public Color neutral = Color.white;
        public Color inactive = new Color32(60, 66, 74, 255);
        public Color muted = new Color32(154, 163, 173, 255);

        private static UiTheme current;
        public static UiTheme Current => current ? current : (current = Resources.Load<UiTheme>("UiTheme") ?? CreateInstance<UiTheme>());
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
