namespace Shooters
{
    /// <summary>What kind of thing a beam reached (from its tag).</summary>
    public enum LaserTarget
    {
        Other,
        ReflectBarrier,
        Receiver,
        Player,
        Enemy,
        BreakableBarrier,
    }

    public enum LaserOutcome
    {
        Nothing,
        Bounce,
        ActivateReceiver,
        CompletePuzzle,
        KillPlayer,
        KillEnemy,
        BreakBarrier,
    }

    /// <summary>
    /// What a laser beam does to the thing it reaches. Segment 0 is the beam straight from the source; each
    /// bounce off a reflect barrier starts the next segment. Puzzles depend on these rules, so they live here
    /// (covered by tests) rather than inside LaserBase.
    /// </summary>
    public static class LaserRules
    {
        public static LaserOutcome Resolve(LaserTarget target, int segment, int maxReflections, bool mainBeamKills)
        {
            var canKill = segment > 0 || mainBeamKills;
            switch (target)
            {
                case LaserTarget.ReflectBarrier:
                    if (segment < maxReflections) return LaserOutcome.Bounce;
                    // Lasers that can't bounce at all burn through reflect barriers; others just stop on them.
                    return maxReflections == 0 ? LaserOutcome.BreakBarrier : LaserOutcome.Nothing;
                case LaserTarget.Receiver:
                    // Reaching a receiver with the final bounce is the solution; earlier segments only power it.
                    return segment > 0 && segment == maxReflections ? LaserOutcome.CompletePuzzle : LaserOutcome.ActivateReceiver;
                case LaserTarget.Player:
                    return canKill ? LaserOutcome.KillPlayer : LaserOutcome.Nothing;
                case LaserTarget.Enemy:
                    return canKill ? LaserOutcome.KillEnemy : LaserOutcome.Nothing;
                case LaserTarget.BreakableBarrier:
                    return LaserOutcome.BreakBarrier;
                default:
                    return LaserOutcome.Nothing;
            }
        }
    }
}
