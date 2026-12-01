using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Drives the global shader value _NeonBeatPulse (1 on each beat, easing to 0 through it) from the audio
    /// clock, so every NeonLit rim and glow breathes with the music. One per scene.
    /// </summary>
    public class BeatPulse : MonoBehaviour
    {
        private static readonly int PulseId = Shader.PropertyToID("_NeonBeatPulse");

        [Tooltip("Higher = sharper flash that dies off faster after the beat.")]
        [SerializeField] private float sharpness = 3f;
        [Tooltip("The bar's first beat pulses this much harder.")]
        [SerializeField] private float downbeatBoost = 1.5f;

        private void Update()
        {
            var clock = BeatClock.Instance;
            float pulse = 0f;
            if (clock != null && clock.IsPlaying && clock.CurrentBeat >= 0)
            {
                pulse = Mathf.Pow(1f - clock.BeatPhase, sharpness);
                if (clock.CurrentBeat % clock.BeatsPerBar == 0) pulse *= downbeatBoost;
            }
            Shader.SetGlobalFloat(PulseId, pulse);
        }

        private void OnDisable() => Shader.SetGlobalFloat(PulseId, 0f);
    }
}
