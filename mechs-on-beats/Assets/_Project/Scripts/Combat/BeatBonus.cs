namespace NeonRhythmBrawl.Combat
{
    /// <summary>Scales a bonus multiplier by beat accuracy: 1 at accuracy 0, the full multiplier at 1.</summary>
    public static class BeatBonus
    {
        public static float Scale(float fullMultiplier, float accuracy)
        {
            if (accuracy <= 0f) return 1f;
            if (accuracy > 1f) accuracy = 1f;
            return 1f + (fullMultiplier - 1f) * accuracy;
        }
    }
}
