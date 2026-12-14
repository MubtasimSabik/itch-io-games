namespace NeonRhythmBrawl.Combat
{
    /// <summary>What the defender did with an incoming hit.</summary>
    public enum HitResult
    {
        /// <summary>Took it: full damage and reaction.</summary>
        Hit,
        /// <summary>Guarded: reduced damage, no stagger.</summary>
        Blocked,
        /// <summary>Guarded at the last moment: no damage, the attacker is stunned instead.</summary>
        Parried,
    }
}
