namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Shared block/parry decision for player and enemies, pure so it's unit-tested. Guarding only works
    /// against hits from the front. A parry deflects only inside its window; a mistimed parry is a commitment
    /// and the hit lands in full. A block always blocks.
    /// </summary>
    public static class GuardRules
    {
        /// <param name="mode">What the defender is doing.</param>
        /// <param name="facing">Defender facing, +1 right / -1 left.</param>
        /// <param name="attackerDx">Attacker x minus defender x.</param>
        /// <param name="guardAge">Seconds since the parry/block started.</param>
        /// <param name="parryWindow">Parry window length in seconds.</param>
        public static HitResult Resolve(GuardMode mode, int facing, float attackerDx, float guardAge, float parryWindow)
        {
            if (mode == GuardMode.None) return HitResult.Hit;
            bool fromFront = attackerDx * facing >= 0f;
            if (!fromFront) return HitResult.Hit;
            if (mode == GuardMode.Block) return HitResult.Blocked;
            return guardAge <= parryWindow ? HitResult.Parried : HitResult.Hit;
        }
    }
}
