using System;
using PortOps.Crane;
using PortOps.Data;
using UnityEngine;

namespace PortOps.UI
{
    /// <summary>
    /// Spreader status lamps above the windscreen (standard on STS/RTG cabs): each lamp lights for a set of spreader states.
    /// Lamp → states mapping and colours are serialized data.
    /// </summary>
    public sealed class SpreaderIndicatorLamps : MonoBehaviour
    {
        [Serializable] public struct Lamp { public Renderer bulb; public Color color; public SpreaderState[] litWhen; public bool blinkWhileChanging; }

        [SerializeField] private SpreaderController spreader;
        [SerializeField] private Lamp[] lamps;
        [SerializeField, Range(0, 1)] private float offLevel = 0.08f;

        private MaterialPropertyBlock mpb;

        public void Configure(SpreaderController s, Lamp[] l) { spreader = s; lamps = l; }

        private void Update()
        {
            if (!spreader || lamps == null) return;
            mpb ??= new MaterialPropertyBlock();
            bool changing = spreader.State == SpreaderState.Locking || spreader.State == SpreaderState.Unlocking;
            foreach (var l in lamps)
            {
                if (!l.bulb) continue;
                bool on = Array.IndexOf(l.litWhen, spreader.State) >= 0;
                if (on && changing && l.blinkWhileChanging) on = Mathf.Repeat(Time.time * 3f, 1f) > 0.5f;
                l.bulb.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", l.color * (on ? 1f : 0.25f));
                mpb.SetColor("_EmissionColor", l.color * (on ? 3f : offLevel));
                l.bulb.SetPropertyBlock(mpb);
            }
        }
    }
}
