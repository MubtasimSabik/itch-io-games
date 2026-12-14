namespace NeonRhythmBrawl.Combat
{
    /// <summary>Scales a bonus multiplier by beat accuracy: 1 at accuracy 0, the full multiplier at 1.</summary>
    public static class BeatBonus
    {
        /// <summary>
        /// Off = player hits are never judged on beat (no bonus, no on-beat feedback). Back on with every new scene
        /// (<see cref="Core.GameSession"/>); the tutorial turns it off in its Start and on again when it introduces
        /// the beat.
        /// </summary>
        public static bool Enabled { get; set; } = true;

        // Statics survive Play mode in the editor when domain reload is off; start every session enabled.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => Enabled = true;

        public static float Scale(float fullMultiplier, float accuracy)
        {
            if (accuracy <= 0f) return 1f;
            if (accuracy > 1f) accuracy = 1f;
            return 1f + (fullMultiplier - 1f) * accuracy;
        }
    }
}
