namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Walk by default; double-tap a direction to run. Running lasts while that direction is held and ends on
    /// release or reversal. Plain C# so the tap timing is unit-tested.
    /// </summary>
    public class DoubleTapRun
    {
        private int heldDirection;
        private int lastTapDirection;
        private float lastTapTime = float.NegativeInfinity;

        public bool Running { get; private set; }

        /// <param name="moveX">Horizontal input, -1..1.</param>
        /// <param name="threshold">|moveX| above this counts as pressed.</param>
        /// <param name="window">Max seconds between the two taps.</param>
        public void Update(float moveX, float threshold, float window, float now)
        {
            int direction = moveX > threshold ? 1 : moveX < -threshold ? -1 : 0;
            if (direction == heldDirection) return;

            if (direction != 0)
            {
                // A fresh press: second tap in the same direction inside the window starts a run.
                Running = direction == lastTapDirection && now - lastTapTime <= window;
                lastTapDirection = direction;
                lastTapTime = now;
            }
            else
            {
                Running = false;
            }
            heldDirection = direction;
        }

        public void Reset()
        {
            Running = false;
            heldDirection = 0;
            lastTapDirection = 0;
            lastTapTime = float.NegativeInfinity;
        }
    }
}
