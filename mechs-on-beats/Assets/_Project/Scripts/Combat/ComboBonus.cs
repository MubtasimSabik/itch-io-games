namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// "A fully landed combo is +1": the finisher earns bonus damage only if every earlier step of the same
    /// chain connected. Pure so the rule is unit-tested.
    /// </summary>
    public static class ComboBonus
    {
        /// <param name="step">0-based step being thrown now.</param>
        /// <param name="comboLength">Steps in the combo.</param>
        /// <param name="earlierStepsLanded">How many earlier steps of this chain hit something.</param>
        public static bool IsFullComboFinisher(int step, int comboLength, int earlierStepsLanded)
        {
            return comboLength > 1 && step == comboLength - 1 && earlierStepsLanded >= step;
        }
    }
}
