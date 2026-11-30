namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Weighted random choice without allocations. Pure so the distribution rule is unit-tested.</summary>
    public static class WeightedPick
    {
        /// <param name="roll">A random number in [0, 1).</param>
        /// <returns>Chosen index, or -1 if every weight is zero.</returns>
        public static int Index(EnemyAttackOption[] options, float roll)
        {
            float total = 0f;
            for (int i = 0; i < options.Length; i++) total += options[i].Weight;
            if (total <= 0f) return -1;

            float target = roll * total;
            for (int i = 0; i < options.Length; i++)
            {
                target -= options[i].Weight;
                if (target < 0f) return i;
            }
            return options.Length - 1; // roll == 1 edge
        }
    }
}
