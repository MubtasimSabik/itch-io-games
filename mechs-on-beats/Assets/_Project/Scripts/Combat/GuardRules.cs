namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Shared block/parry decision for player and enemies, pure so it's unit-tested: guarding only works
    /// against hits from the front, and only the first moments of a guard count as a parry.
    /// </summary>
    public static class GuardRules
    {
        /// <param name="guarding">Defender is in its guard state.</param>
        /// <param name="facing">Defender facing, +1 right / -1 left.</param>
        /// <param name="attackerDx">Attacker x minus defender x.</param>
        /// <param name="guardAge">Seconds since the guard started.</param>
        /// <param name="parryWindow">Parry window length in seconds.</param>
        public static HitResult Resolve(bool guarding, int facing, float attackerDx, float guardAge, float parryWindow)
        {
            if (!guarding) return HitResult.Hit;
            bool fromFront = attackerDx * facing >= 0f;
            if (!fromFront) return HitResult.Hit;
            return guardAge <= parryWindow ? HitResult.Parried : HitResult.Blocked;
        }
    }
}
