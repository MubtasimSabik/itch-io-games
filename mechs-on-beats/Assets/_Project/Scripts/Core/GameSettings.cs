using System;
using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Player options, saved in PlayerPrefs. Main volume scales everything (AudioListener.volume) and can go to 0,
    /// which mutes the game; Music (the song, via MusicVolume) and FX (hit sounds, via HitAudio) are mixes under
    /// it and bottom out at <see cref="MinMixVolume"/> so they can't be silenced on their own. Applied at startup.
    /// </summary>
    public static class GameSettings
    {
        private const string MainKey = "NRB.MasterVolume"; // same key the old volume slider used
        private const string FxKey = "NRB.FxVolume";
        private const string MusicKey = "NRB.MusicVolume";

        /// <summary>Lowest Music / FX setting (20%). Only Main can mute.</summary>
        public const float MinMixVolume = 0.2f;

        public static event Action Changed;

        public static float MainVolume { get; private set; } = 0.8f;
        public static float FxVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            MainVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MainKey, 0.8f));
            FxVolume = ClampMix(PlayerPrefs.GetFloat(FxKey, 1f));
            MusicVolume = ClampMix(PlayerPrefs.GetFloat(MusicKey, 1f));
            AudioListener.volume = MainVolume;
        }

        public static void SetMainVolume(float value)
        {
            MainVolume = Mathf.Clamp01(value);
            AudioListener.volume = MainVolume;
            PlayerPrefs.SetFloat(MainKey, MainVolume);
            Changed?.Invoke();
        }

        public static void SetMusicVolume(float value)
        {
            MusicVolume = ClampMix(value);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            Changed?.Invoke();
        }

        public static void SetFxVolume(float value)
        {
            FxVolume = ClampMix(value);
            PlayerPrefs.SetFloat(FxKey, FxVolume);
            Changed?.Invoke();
        }

        private static float ClampMix(float value) => Mathf.Clamp(value, MinMixVolume, 1f);

        /// <summary>Write to disk (PlayerPrefs.Save is slow-ish, so call it when a menu closes, not per slider tick).</summary>
        public static void Save() => PlayerPrefs.Save();
    }
}
