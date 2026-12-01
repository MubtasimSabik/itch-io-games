using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Hit sounds from GameEvents. Light/heavy punch bodies by damage, a separate thud when the player gets hit,
    /// a metallic clank on block, a bell clang on parry, and a bright pitched-up layer on top of on-beat hits so
    /// the player can hear when they nailed the rhythm. Plays through a small pool of 2D AudioSources
    /// (round-robin, no allocations) so overlapping hits don't cut each other off.
    /// </summary>
    public class HitAudio : MonoBehaviour
    {
        [Header("Clips (random pick per hit)")]
        [SerializeField] private AudioClip[] lightHits;
        [SerializeField] private AudioClip[] heavyHits;
        [SerializeField] private AudioClip[] playerHurt;
        [SerializeField] private AudioClip[] blocked;
        [SerializeField] private AudioClip[] parried;
        [Tooltip("Layered on top of on-beat hits (and on-beat parries).")]
        [SerializeField] private AudioClip[] onBeatLayer;

        [Header("Mix")]
        [Tooltip("Attacks with at least this much base damage use the heavy hit sounds.")]
        [SerializeField] private float heavyDamage = 15f;
        [SerializeField, Range(0f, 1f)] private float hitVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float hurtVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float guardVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float onBeatVolume = 0.6f;
        [Tooltip("Pitch of the on-beat layer; above 1 makes it brighter.")]
        [SerializeField] private float onBeatPitch = 1.5f;
        [Tooltip("Random ± pitch on every sound so repeats don't sound copy-pasted.")]
        [SerializeField] private float pitchJitter = 0.06f;
        [SerializeField, Min(2)] private int voices = 8;

        private AudioSource[] pool;
        private int next;

        private void Awake()
        {
            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                pool[i] = source;
            }

            // The SFX import without "Preload Audio Data", so load them now: otherwise the first play of each clip
            // waits on loading, and on the web (async decode) early hits can be silent.
            Preload(lightHits);
            Preload(heavyHits);
            Preload(playerHurt);
            Preload(blocked);
            Preload(parried);
            Preload(onBeatLayer);
        }

        private static void Preload(AudioClip[] clips)
        {
            if (clips == null) return;
            foreach (var clip in clips)
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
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
            if (info.Blocked)
            {
                Play(blocked, guardVolume, 1f);
                return;
            }

            bool playerHit = info.Target != null && info.Target.Owner != null
                             && info.Target.Owner.TryGetComponent(out PlayerController _);
            if (playerHit)
            {
                Play(playerHurt, hurtVolume, 1f);
                return;
            }

            bool heavy = info.Attack != null && info.Attack.Damage >= heavyDamage;
            Play(heavy ? heavyHits : lightHits, hitVolume, 1f);
            // Louder the closer to the beat, so the layer itself teaches the timing.
            if (info.OnBeat) Play(onBeatLayer, onBeatVolume * Mathf.Max(0.5f, info.BeatAccuracy), onBeatPitch);
        }

        private void OnParry(DamageInfo info, bool onBeat)
        {
            Play(parried, guardVolume, 1f);
            if (onBeat) Play(onBeatLayer, onBeatVolume, onBeatPitch);
        }

        private void Play(AudioClip[] clips, float volume, float pitch)
        {
            if (clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            var source = pool[next];
            next = (next + 1) % pool.Length;
            source.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            source.PlayOneShot(clip, volume * GameSettings.FxVolume);
        }
    }
}
