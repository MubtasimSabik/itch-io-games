using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Top-centre beat ring (developer design 2026-12-02, replaced the orb-and-track beat bar for being too loud):
    /// one small soft-blue circle. A thin approach ring closes in on it over each beat and lands on it exactly on
    /// the beat (the timing cue), the circle gives a gentle pulse on the beat, and flares (bright flash, pop, shockwave) only when the player lands an
    /// on-beat hit or parry. Reads BeatClock (audio time); reactions run on unscaled time so hit-stop can't freeze them.
    /// </summary>
    public class BeatRing : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] private RectTransform ring;
        [SerializeField] private Image ringImage;
        [SerializeField] private Image ringGlow;
        [SerializeField] private RectTransform shockwave;
        [SerializeField] private Image shockwaveImage;
        [SerializeField] private RectTransform approach;
        [SerializeField] private Image approachImage;

        [Header("Colours (soft neon blue)")]
        [SerializeField] private Color idleColor = new Color(0.30f, 0.62f, 0.85f, 0.45f);
        [SerializeField] private Color beatColor = new Color(0.50f, 0.85f, 1f, 0.9f);
        [SerializeField] private Color hitColor = new Color(0.88f, 0.97f, 1f, 1f);

        [Header("Approach ring")]
        [Tooltip("Approach ring size at the start of each beat, as a multiple of the ring.")]
        [SerializeField] private float approachStartScale = 2.6f;
        [Tooltip("Speed curve: 1 = constant shrink; above 1 it starts slow and closes in faster near the beat.")]
        [SerializeField, Range(0.5f, 3f)] private float approachEase = 1f;
        [Tooltip("Opacity when it lands on the ring.")]
        [SerializeField, Range(0f, 1f)] private float approachAlpha = 0.7f;
        [Tooltip("Fraction of the beat it takes to fade in after it appears.")]
        [SerializeField, Range(0f, 0.9f)] private float approachFadeIn = 0.35f;

        [Header("Every beat")]
        [Tooltip("How far the ring brightens towards Beat Color as the next beat approaches (0 = no anticipation).")]
        [SerializeField, Range(0f, 1f)] private float anticipation = 0.15f;
        [Tooltip("Fraction of the beat, before it lands, over which the anticipation builds.")]
        [SerializeField, Range(0.05f, 1f)] private float anticipationSpan = 0.3f;
        [Tooltip("How far the ring brightens towards Beat Color on the beat (0..1).")]
        [SerializeField, Range(0f, 1f)] private float pulseStrength = 0.8f;
        [Tooltip("Ring grows by this much on the beat.")]
        [SerializeField] private float pulsePop = 0.1f;
        [Tooltip("Seconds the beat pulse takes to fade.")]
        [SerializeField] private float pulseFade = 0.3f;
        [Tooltip("Glow opacity at the peak of a beat pulse.")]
        [SerializeField, Range(0f, 1f)] private float pulseGlow = 0.25f;

        [Header("On-beat hit / parry")]
        [SerializeField] private float hitPop = 0.3f;
        [SerializeField] private float hitFade = 0.35f;
        [SerializeField, Range(0f, 1f)] private float hitGlow = 0.8f;
        [Tooltip("The shockwave grows to this multiple of the ring's size.")]
        [SerializeField] private float shockwaveScale = 2.2f;
        [SerializeField] private float shockwaveTime = 0.3f;

        private float pulse;     // 1 on each beat, fades to 0
        private float flare;     // 1 when the player matches a beat, fades to 0
        private float wave = 1f; // shockwave progress, 1 = finished
        private bool subscribed;

        private void OnEnable()
        {
            GameEvents.OnHit += HandleHit;
            GameEvents.OnParry += HandleParry;
            TrySubscribeClock();
        }

        private void OnDisable()
        {
            GameEvents.OnHit -= HandleHit;
            GameEvents.OnParry -= HandleParry;
            if (subscribed && BeatClock.Instance != null) BeatClock.Instance.OnBeat -= HandleBeat;
            subscribed = false;
        }

        private void TrySubscribeClock()
        {
            if (subscribed || BeatClock.Instance == null) return;
            BeatClock.Instance.OnBeat += HandleBeat;
            subscribed = true;
        }

        private void HandleBeat(int beat) => pulse = 1f;

        // Only the player's hitboxes apply the beat bonus, so OnBeat on a hit means the player matched the beat.
        private void HandleHit(DamageInfo info)
        {
            if (info.OnBeat && !info.Blocked) Flare();
        }

        private void HandleParry(DamageInfo info, bool onBeat)
        {
            // Raised by the attacker's hitbox; it's the player's parry when the target is the player.
            if (onBeat && info.Target != null && info.Target.GetComponentInParent<Player.PlayerController>() != null)
                Flare();
        }

        private void Flare()
        {
            flare = 1f;
            wave = 0f;
        }

        // Fades the ring out while a track marked Hide Beat Hud plays. Done on its children's own canvas groups,
        // so it stacks with any fade a director puts on this object (the tutorial fades the ring in).
        private CanvasGroup[] musicGroups;
        private float musicAlpha = 1f;
        [Tooltip("Seconds to fade in or out when the music hides/shows the ring.")]
        [SerializeField] private float musicFadeTime = 0.6f;

        private void UpdateMusicVisibility(BeatClock clock, float dt)
        {
            var map = clock != null ? clock.Map : null;
            float target = map != null && map.HideBeatHud ? 0f : 1f;
            if (musicGroups == null)
            {
                musicGroups = new CanvasGroup[transform.childCount];
                for (int i = 0; i < musicGroups.Length; i++)
                {
                    var child = transform.GetChild(i).gameObject;
                    var group = child.GetComponent<CanvasGroup>();
                    if (group == null) group = child.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.interactable = false;
                    musicGroups[i] = group;
                }
                musicAlpha = target; // no fade on the first frame
            }
            musicAlpha = musicFadeTime > 0f ? Mathf.MoveTowards(musicAlpha, target, dt / musicFadeTime) : target;
            foreach (var group in musicGroups)
                if (group != null) group.alpha = musicAlpha;
        }

        private void Update()
        {
            TrySubscribeClock();
            UpdateMusicVisibility(BeatClock.Instance, Time.unscaledDeltaTime);
            float dt = Time.unscaledDeltaTime;
            pulse = pulseFade > 0f ? Mathf.Max(0f, pulse - dt / pulseFade) : 0f;
            flare = hitFade > 0f ? Mathf.Max(0f, flare - dt / hitFade) : 0f;
            if (wave < 1f) wave = shockwaveTime > 0f ? Mathf.Min(1f, wave + dt / shockwaveTime) : 1f;

            var clock = BeatClock.Instance;
            bool playing = clock != null && clock.IsPlaying;
            // 0 until the last part of the beat, rising to 1 as the next beat lands.
            float ahead = playing ? Mathf.Clamp01((clock.BeatPhase - (1f - anticipationSpan)) / anticipationSpan) : 0f;

            float p = pulse * pulse; // ease out
            float f = flare * flare;
            float lit = Mathf.Max(anticipation * ahead * ahead, pulseStrength * p);
            Color c = Color.Lerp(idleColor, beatColor, lit);
            ringImage.color = Color.Lerp(c, hitColor, f);
            ring.localScale = Vector3.one * (1f + pulsePop * p + hitPop * f);

            if (ringGlow != null)
            {
                var g = beatColor;
                g.a = Mathf.Max(pulseGlow * p, hitGlow * f);
                ringGlow.color = g;
            }

            UpdateApproach(clock, playing);

            if (shockwave != null)
            {
                bool show = wave < 1f;
                shockwaveImage.enabled = show;
                if (show)
                {
                    shockwave.localScale = Vector3.one * Mathf.Lerp(1f, shockwaveScale, 1f - (1f - wave) * (1f - wave));
                    var w = hitColor;
                    w.a = 1f - wave;
                    shockwaveImage.color = w;
                }
            }
        }

        private void UpdateApproach(BeatClock clock, bool playing)
        {
            if (approach == null) return;
            approachImage.enabled = playing;
            if (!playing) return;

            // Phase 0 → 1 over the beat: the ring shrinks from its start size onto the circle as the beat lands.
            float phase = clock.BeatPhase;
            float t = Mathf.Pow(phase, approachEase);
            approach.localScale = Vector3.one * Mathf.Lerp(approachStartScale, 1f, t);
            var c = beatColor;
            c.a = approachAlpha * (approachFadeIn > 0f ? Mathf.Clamp01(phase / approachFadeIn) : 1f);
            approachImage.color = c;
        }
    }
}
