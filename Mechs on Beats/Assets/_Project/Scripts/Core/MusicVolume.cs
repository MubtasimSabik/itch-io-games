using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Applies the Music option to the song's AudioSource (sits next to BeatClock). The source's own volume is
    /// the mix baseline, captured once; the option scales it. Main volume still applies on top via the listener.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicVolume : MonoBehaviour
    {
        private AudioSource source;
        private float baseVolume;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
            Apply();
        }

        private void OnEnable() => GameSettings.Changed += Apply;
        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply()
        {
            if (source != null) source.volume = baseVolume * GameSettings.MusicVolume;
        }
    }
}
