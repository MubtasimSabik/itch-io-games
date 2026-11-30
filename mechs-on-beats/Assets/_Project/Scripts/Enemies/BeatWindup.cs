namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Picks which beat an enemy's strike lands on: the next beat if there's at least
    /// <c>minWindupBeats</c> of warning left, otherwise the one after. Pure so the rule is unit-tested.
    /// </summary>
    public static class BeatWindup
    {
        /// <param name="beatPosition">Current fractional beat position.</param>
        /// <param name="minWindupBeats">Minimum telegraph length, in beats.</param>
        /// <returns>The whole beat number the strike should land on.</returns>
        public static int TargetBeat(double beatPosition, double minWindupBeats)
        {
            int target = (int)System.Math.Floor(beatPosition) + 1;
            while (target - beatPosition < minWindupBeats) target++;
            return target;
        }
    }
}
