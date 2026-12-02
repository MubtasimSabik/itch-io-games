using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// "A cutscene has the player's controls": counted, so overlapping scenes work. While it's held every enemy holds
    /// still (no attacks, no moving), so grunts brought in with a boss don't hit the player during the boss's talk
    /// (developer 2026-12-02). Cutscene.LockPlayer / ReleasePlayer take and give it back.
    /// </summary>
    public static class StoryLock
    {
        public static int Count { get; private set; }
        public static bool Active => Count > 0;

        public static void Acquire() => Count++;
        public static void Release() => Count = Mathf.Max(0, Count - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Count = 0;

        // A scene change mid-cutscene (the tutorial's ending drops into Stage 1 still locked) must not leave it held.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookSceneLoads() =>
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, mode) =>
            {
                if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single) Count = 0;
            };
    }
}
