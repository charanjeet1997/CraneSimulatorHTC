using PortOps.Data;

namespace PortOps
{
    /// <summary>Reason code / spreader state → text, looked up in the UiText table (no strings in code).</summary>
    public static class InterlockText
    {
        public static string For(InterlockReason reason)
        {
            if (reason == InterlockReason.None) return string.Empty;
            if (reason == InterlockReason.SpreaderTooLow) return "LOW SPREADER: Lift container holder up before moving crane";
            return UiText.Get("interlock." + reason);
        }
        public static string For(SpreaderState s, bool visitor) => UiText.Get($"spreader.{s}.{(visitor ? "visitor" : "operator")}");
    }
}
