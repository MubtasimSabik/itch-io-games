using System;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Which player controls respond. The tutorial unlocks them one lesson at a time (developer design 2026-12-02);
    /// everywhere else the player has <see cref="All"/>. Locked buttons are ignored at the input reader, so no state
    /// needs to know about the tutorial.
    /// </summary>
    [Flags]
    public enum PlayerControls
    {
        None = 0,
        Move = 1 << 0,
        /// <summary>Double-tap run.</summary>
        Run = 1 << 1,
        /// <summary>Jump (and with it drop-through and every air attack).</summary>
        Jump = 1 << 2,
        Punch = 1 << 3,
        Kick = 1 << 4,
        Parry = 1 << 5,
        Block = 1 << 6,
        All = Move | Run | Jump | Punch | Kick | Parry | Block,
    }
}
