using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// On-beat hits and parries kick the chromatic aberration up for a moment (unscaled time, so it plays
    /// through hit-stop). Works on the Volume's runtime profile copy, never the asset.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class OnBeatPostFX : MonoBehaviour
    {
        [SerializeField] private float onBeatChroma = 0.8f;
        [SerializeField] private float parryChroma = 1f;
        [Tooltip("Chroma units lost per second.")]
        [SerializeField] private float decay = 4f;

        private ChromaticAberration chroma;
        private float amount;

        private void Awake()
        {
            // .profile clones the shared asset so play mode never edits it.
            var profile = GetComponent<Volume>().profile;
            if (profile != null && profile.TryGet(out chroma)) chroma.intensity.overrideState = true;
        }

        private void OnEnable()
        {
            GameEvents.OnHit += OnHit;
            GameEvents.OnParry += OnParry;
        }

        private void OnDisable()
        {
            GameEvents.OnHit -= OnHit;
            GameEvents.OnParry -= OnParry;
        }

        private void OnHit(DamageInfo info)
        {
            if (info.OnBeat && !info.Blocked) amount = Mathf.Max(amount, onBeatChroma * Mathf.Max(0.5f, info.BeatAccuracy));
        }

        private void OnParry(DamageInfo info, bool onBeat)
        {
            if (onBeat) amount = Mathf.Max(amount, parryChroma);
        }

        private void Update()
        {
            if (chroma == null) return;
            amount = Mathf.MoveTowards(amount, 0f, decay * Time.unscaledDeltaTime);
            chroma.intensity.value = Mathf.Clamp01(amount);
        }
    }
}
