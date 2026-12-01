using System;
using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Player options, saved in PlayerPrefs: Main volume (everything, via AudioListener.volume) and FX volume
    /// (hit sounds, multiplied in by HitAudio). Applied automatically when the game starts.
    /// </summary>
    public static class GameSettings
    {
        private const string MainKey = "NRB.MasterVolume"; // same key the old volume slider used
        private const string FxKey = "NRB.FxVolume";

        public static event Action Changed;

        public static float MainVolume { get; private set; } = 0.8f;
        public static float FxVolume { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            MainVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MainKey, 0.8f));
            FxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(FxKey, 1f));
            AudioListener.volume = MainVolume;
        }

        public static void SetMainVolume(float value)
        {
            MainVolume = Mathf.Clamp01(value);
            AudioListener.volume = MainVolume;
            PlayerPrefs.SetFloat(MainKey, MainVolume);
            Changed?.Invoke();
        }

        public static void SetFxVolume(float value)
        {
            FxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(FxKey, FxVolume);
            Changed?.Invoke();
        }

        /// <summary>Write to disk (PlayerPrefs.Save is slow-ish, so call it when a menu closes, not per slider tick).</summary>
        public static void Save() => PlayerPrefs.Save();
    }
}
