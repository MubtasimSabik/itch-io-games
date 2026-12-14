namespace NeonRhythmBrawl.Combat
{
    /// <summary>What a defender is doing with its guard when a hit arrives.</summary>
    public enum GuardMode
    {
        None,
        /// <summary>Timed deflect (its own button). Only its first moments count.</summary>
        Parry,
        /// <summary>Held guard: reduced damage, no stagger.</summary>
        Block,
    }
}
