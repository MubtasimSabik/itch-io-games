using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// A floor vent that blasts a column of fire and sparks ON THE BEAT (Stage 3's hazard, 2026-12-02; first steam,
    /// changed to fire by the developer: steam shouldn't hurt robots, fire does): every <see cref="everyBeats"/> beats
    /// (shifted by <see cref="phase"/>), it glows on the beat before (the warning), then bursts on the beat: a flame
    /// plume, a spray of sparks and a hitbox (Hazard_Flame AttackData) that launches anyone in it, player and enemies
    /// alike, so it can be crossed in rhythm or used to toss grunts. Driven by BeatClock.OnBeat, so it keeps time with
    /// the music through hit-stop and pauses. Vents in a row with rising phases make a wave.
    /// </summary>
    public class FlameVent : MonoBehaviour
    {
        [SerializeField] private Hitbox hitbox;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("steam")] private AttackData flame;
        [SerializeField] private ParticleSystem plume;
        [Tooltip("Sparks sprayed with each burst (optional).")]
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light glow;

        [Header("Rhythm")]
        [Tooltip("Bursts every this many beats (4 = once a bar at 4/4).")]
        [SerializeField, Min(1)] private int everyBeats = 4;
        [Tooltip("Which beat of the cycle it bursts on (0..everyBeats-1); vents in a row with 0,1,2 fire one after another.")]
        [SerializeField, Min(0)] private int phase;

        [Header("Burst")]
        [Tooltip("Seconds the fire hurts after the beat.")]
        [SerializeField] private float activeTime = 0.3f;
        [SerializeField] private int burstParticles = 45;
        [SerializeField] private int burstSparks = 30;
        [SerializeField] private float warnIntensity = 3f;
        [SerializeField] private float burstIntensity = 10f;
        [Tooltip("How fast the glow fades after a burst (intensity per second).")]
        [SerializeField] private float glowFade = 18f;

        private BeatClock clock;
        private float activeUntil;
        private float glowLevel;
        private bool fading;

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (clock != null) clock.OnBeat -= HandleBeat;
            clock = null;
            if (hitbox != null) hitbox.Deactivate();
        }

        private void Subscribe()
        {
            if (clock != null || BeatClock.Instance == null) return;
            clock = BeatClock.Instance;
            clock.OnBeat += HandleBeat;
        }

        private void HandleBeat(int beat)
        {
            int k = ((beat - phase) % everyBeats + everyBeats) % everyBeats;
            if (k == 0) Burst();
            else if (k == everyBeats - 1)
            {
                // The beat before: warn, and hold it until the burst.
                glowLevel = Mathf.Max(glowLevel, warnIntensity);
                fading = false;
            }
        }

        private void Burst()
        {
            if (hitbox != null && flame != null)
            {
                hitbox.Activate(flame, 1);
                activeUntil = Time.time + activeTime;
            }
            if (plume != null) plume.Emit(burstParticles);
            if (sparks != null) sparks.Emit(burstSparks);
            glowLevel = burstIntensity;
            fading = true;
        }

        private void Update()
        {
            if (clock == null) Subscribe(); // the clock may start after us
            if (hitbox != null && hitbox.IsActive && Time.time >= activeUntil) hitbox.Deactivate();
            if (glow != null)
            {
                if (fading)
                {
                    glowLevel = Mathf.MoveTowards(glowLevel, 0f, glowFade * Time.deltaTime);
                    if (glowLevel <= 0f) fading = false;
                }
                glow.intensity = glowLevel;
            }
        }
    }
}
