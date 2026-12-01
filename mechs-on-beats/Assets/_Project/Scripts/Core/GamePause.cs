using System;
using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Game-wide pause. HitStop (the timeScale owner) reads <see cref="IsPaused"/> and holds timeScale at 0, the
    /// BeatClock pauses the song and its clock together so the beat stays in sync on resume, and the player /
    /// enemy controllers and input reader skip their updates.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }
        public static event Action<bool> Changed;

        public static void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            if (BeatClock.Instance != null) BeatClock.Instance.SetPaused(paused);
            Changed?.Invoke(paused);
        }

        // A new scene (e.g. back to the main menu) always starts unpaused.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsPaused = false;
    }
}
