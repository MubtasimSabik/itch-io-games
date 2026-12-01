using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Top-centre beat bar (developer design 2026-12-02): an orb slides along a track and reaches the target ring
    /// at the right end exactly on each beat. When the player lands an on-beat hit or parry, the ring flares
    /// (bright flash, pop, shockwave); a beat nobody matched only gets a soft, mellow glow.
    /// The orb reads BeatClock (audio time) so hit-stop and frame hitches can't desync it; the ring's reactions
    /// animate on unscaled time so they keep moving during hit-stop.
    /// </summary>
    public class BeatBar : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform orb;
        [SerializeField] private Image orbImage;
        [SerializeField] private Image orbGlow;
        [SerializeField] private RectTransform ring;
        [SerializeField] private Image ringImage;
        [SerializeField] private Image ringGlow;
        [SerializeField] private RectTransform shockwave;
        [SerializeField] private Image shockwaveImage;

        [Header("Orb")]
        [Tooltip("Where the orb appears, as a fraction of the track (0 = left end, 1 = the ring).")]
        [SerializeField, Range(0f, 0.9f)] private float orbStart = 0f;
        [Tooltip("Fraction of the beat the orb takes to fade in after it reappears at the start.")]
        [SerializeField, Range(0f, 0.5f)] private float orbFadeIn = 0.15f;
        [Tooltip("Speed curve: 1 = constant speed; above 1 the orb speeds up as it nears the ring.")]
        [SerializeField, Range(0.5f, 3f)] private float orbEase = 1f;
        [SerializeField] private Color orbColor = new Color(1f, 0.42f, 0.16f);
        [Tooltip("Orb colour on the way to the bar's first beat.")]
        [SerializeField] private Color downbeatOrbColor = new Color(1f, 0.17f, 0.84f);

        [Header("Ring")]
        [SerializeField] private Color ringIdleColor = new Color(0.55f, 0.25f, 0.12f);
        [Tooltip("Ring colour on a beat nobody matched (the 'mellow' pulse).")]
        [SerializeField] private Color ringBeatColor = new Color(1f, 0.5f, 0.22f);
        [Tooltip("Ring colour when the player matches the beat.")]
        [SerializeField] private Color ringHitColor = new Color(1f, 0.95f, 0.75f);
        [Tooltip("How far the ring brightens towards Ring Beat Color on an unmatched beat (0..1).")]
        [SerializeField, Range(0f, 1f)] private float mellowStrength = 0.45f;
        [Tooltip("Ring grows by this much on an unmatched beat.")]
        [SerializeField] private float mellowPop = 0.06f;
        [Tooltip("Seconds the mellow pulse takes to fade.")]
        [SerializeField] private float mellowFade = 0.25f;
        [Tooltip("Ring grows by this much when the player matches the beat.")]
        [SerializeField] private float hitPop = 0.35f;
        [Tooltip("Seconds the matched-beat flare takes to fade.")]
        [SerializeField] private float hitFade = 0.35f;

        [Header("Shockwave (matched beats)")]
        [Tooltip("The shockwave grows to this multiple of the ring's size.")]
        [SerializeField] private float shockwaveScale = 2.4f;
        [SerializeField] private float shockwaveTime = 0.3f;

        private float mellow;   // 1 on an unmatched beat, fades to 0
        private float flare;    // 1 when the player matches a beat, fades to 0
        private float wave = 1f; // 0..1 shockwave progress, 1 = finished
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

        private void HandleBeat(int beat)
        {
            // A flare already running (the hit came just before the beat) beats the mellow pulse.
            if (flare < 0.5f) mellow = 1f;
        }

        // Only the player's hitboxes apply the beat bonus, so OnBeat on a hit means the player matched the beat.
        private void HandleHit(DamageInfo info)
        {
            if (info.OnBeat && !info.Blocked) Flare();
        }

        private void HandleParry(DamageInfo info, bool onBeat)
        {
            // Parries are raised by the attacker's hitbox; it's the player's parry when the target is the player.
            if (onBeat && info.Target != null && info.Target.GetComponentInParent<Player.PlayerController>() != null)
                Flare();
        }

        private void Flare()
        {
            flare = 1f;
            mellow = 0f;
            wave = 0f;
        }

        private void Update()
        {
            TrySubscribeClock();
            float dt = Time.unscaledDeltaTime;

            var clock = BeatClock.Instance;
            bool playing = clock != null && clock.IsPlaying && clock.BeatPosition >= -1.0;
            UpdateOrb(clock, playing);

            mellow = mellowFade > 0f ? Mathf.Max(0f, mellow - dt / mellowFade) : 0f;
            flare = hitFade > 0f ? Mathf.Max(0f, flare - dt / hitFade) : 0f;
            if (wave < 1f) wave = shockwaveTime > 0f ? Mathf.Min(1f, wave + dt / shockwaveTime) : 1f;

            float m = mellow * mellow;      // ease out
            float f = flare * flare;
            Color c = Color.Lerp(ringIdleColor, ringBeatColor, m * mellowStrength);
            c = Color.Lerp(c, ringHitColor, f);
            ringImage.color = c;
            ring.localScale = Vector3.one * (1f + mellowPop * m + hitPop * f);
            if (ringGlow != null)
            {
                var g = ringBeatColor;
                g.a = Mathf.Max(0.25f * m, 0.9f * f);
                ringGlow.color = g;
            }

            if (shockwave != null)
            {
                bool show = wave < 1f;
                shockwaveImage.enabled = show;
                if (show)
                {
                    shockwave.localScale = Vector3.one * Mathf.Lerp(1f, shockwaveScale, 1f - (1f - wave) * (1f - wave));
                    var w = ringHitColor;
                    w.a = 1f - wave;
                    shockwaveImage.color = w;
                }
            }
        }

        private void UpdateOrb(BeatClock clock, bool playing)
        {
            if (!playing)
            {
                orbImage.enabled = false;
                if (orbGlow != null) orbGlow.enabled = false;
                return;
            }

            // Phase runs 0 (just after a beat) → 1 (the next beat): the orb arrives at the ring as phase reaches 1.
            float phase = clock.BeatPhase;
            float t = Mathf.Pow(phase, orbEase);
            float width = track.rect.width;
            float ringX = ring.anchoredPosition.x;
            float startX = Mathf.Lerp(ringX - width, ringX, orbStart);
            orb.anchoredPosition = new Vector2(Mathf.Lerp(startX, ringX, t), orb.anchoredPosition.y);

            bool toDownbeat = (clock.CurrentBeat + 1) % clock.BeatsPerBar == 0;
            var col = toDownbeat ? downbeatOrbColor : orbColor;
            col.a = orbFadeIn > 0f ? Mathf.Clamp01(phase / orbFadeIn) : 1f;
            orbImage.enabled = true;
            orbImage.color = col;
            if (orbGlow != null)
            {
                orbGlow.enabled = true;
                col.a *= 0.5f;
                orbGlow.color = col;
            }
        }
    }
}
