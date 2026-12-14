namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Remembers when something happened and answers "was it within the last N seconds?".
    /// Backs input buffering (jump/attack/guard pressed slightly early) and coyote time
    /// (grounded slightly ago). Times are passed in so it stays testable and follows scaled gameplay time.
    /// </summary>
    public class TimeWindow
    {
        private float stamp = float.NegativeInfinity;

        public void Mark(float now) => stamp = now;
        public void Clear() => stamp = float.NegativeInfinity;
        public bool IsOpen(float now, float duration) => now - stamp <= duration;

        /// <summary>Returns true and clears if open, so one press triggers one action.</summary>
        public bool Consume(float now, float duration)
        {
            if (!IsOpen(now, duration)) return false;
            Clear();
            return true;
        }
    }
}
