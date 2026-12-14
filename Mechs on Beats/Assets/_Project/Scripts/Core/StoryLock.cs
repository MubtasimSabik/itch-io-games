using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// "A cutscene has the player's controls": counted, so overlapping scenes work. While it's held every enemy holds
    /// still (no attacks, no moving), so grunts brought in with a boss don't hit the player during the boss's talk.
    /// Cutscene.LockPlayer / ReleasePlayer take and give it back.
    /// </summary>
    public static class StoryLock
    {
        public static int Count { get; private set; }
        public static bool Active => Count > 0;

        public static void Acquire() => Count++;
        public static void Release() => Count = Mathf.Max(0, Count - 1);

        /// <summary>Released by every holder at once. <see cref="GameSession"/> does this on every scene load.</summary>
        public static void Reset() => Count = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Count = 0;
    }
}
