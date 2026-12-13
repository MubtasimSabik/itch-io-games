namespace NeonRhythmBrawl.Core
{
    /// <summary>Single F1 switch shared by every debug overlay so they toggle together.</summary>
    public static class DebugOverlay
    {
        /// <summary>Off until F1 (no debug labels unless asked for).</summary>
        public static bool Visible;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Visible = false;
    }
}
