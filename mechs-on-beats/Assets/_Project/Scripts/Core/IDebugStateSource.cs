namespace NeonRhythmBrawl.Core
{
    /// <summary>Anything whose current FSM state should be drawn by <see cref="FsmDebugLabel"/>.</summary>
    public interface IDebugStateSource
    {
        string DebugStateName { get; }
    }
}
