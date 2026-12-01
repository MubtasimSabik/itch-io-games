using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Hit sounds from GameEvents: one metal impact for every landed hit, a separate thud when the player gets hit,
    /// a clink on block, a parry sound, a "combo landed" layer when a combo finisher connects, and an on-beat layer
    /// on top of on-beat hits so the player can hear when they nailed the rhythm. Plays through a small pool of 2D AudioSources
    /// (round-robin, no allocations) so overlapping hits don't cut each other off.
    /// </summary>
    public class HitAudio : MonoBehaviour
    {
        [Header("Clips (random pick per hit)")]
        [FormerlySerializedAs("lightHits")]
        [SerializeField] private AudioClip[] hits;
        [SerializeField] private AudioClip[] playerHurt;
        [SerializeField] private AudioClip[] blocked;
        [SerializeField] private AudioClip[] parried;
        [Tooltip("Layered on top of on-beat hits (and on-beat parries).")]
        [SerializeField] private AudioClip[] onBeatLayer;
        [Tooltip("Layered on top when one of the finishers below lands (the end of a combo).")]
        [SerializeField] private AudioClip[] comboLanded;
        [SerializeField] private AttackData[] finishers;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float hitVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float hurtVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float guardVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float onBeatVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float comboVolume = 0.8f;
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
            Preload(hits);
            Preload(comboLanded);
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

            // A finisher replaces the regular hit with its own sound (developer design); other hits use the metal hit.
            if (IsFinisher(info.Attack)) Play(comboLanded, comboVolume, 1f);
            else Play(hits, hitVolume, 1f);
            // Louder the closer to the beat, so the layer itself teaches the timing.
            if (info.OnBeat) Play(onBeatLayer, onBeatVolume * Mathf.Max(0.5f, info.BeatAccuracy), onBeatPitch);
        }

        private bool IsFinisher(AttackData attack)
        {
            if (attack == null || finishers == null) return false;
            for (int i = 0; i < finishers.Length; i++)
                if (finishers[i] == attack) return true;
            return false;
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
