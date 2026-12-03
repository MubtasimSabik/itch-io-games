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
    /// Enemies read <see cref="Active"/> and <see cref="BurstsWithin"/> to keep out of the fire in time (developer
    /// 2026-12-02: the fire hurts them too, but they shouldn't walk or patrol into it).
    /// </summary>
    public class FlameVent : MonoBehaviour
    {
        [SerializeField] private Hitbox hitbox;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("steam")] private AttackData flame;
        [SerializeField] private ParticleSystem plume;
        [Tooltip("Sparks sprayed with each burst (optional).")]
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light glow;

        [Tooltip("Stays shut (no warning glow, no fire) until Open() is called, e.g. a boss arena's vents that only " +
                 "start once the boss's talk ends (Stage 3, developer 2026-12-03).")]
        [SerializeField] private bool startsClosed;

        [Header("Opening (vents that start closed)")]
        [Tooltip("The grate swings up on its back edge to this angle when the vent opens (developer 2026-12-03: a shut " +
                 "vent's grate stayed flat when it started firing). 90 = straight up.")]
        [SerializeField] private float lidOpenAngle = 105f;
        [SerializeField] private float lidOpenTime = 0.35f;
        [Tooltip("Colour of the glowing vent mouth the open grate reveals (HDR).")]
        [SerializeField, ColorUsage(false, true)] private Color mouthGlow = new Color(1f, 0.42f, 0.08f) * 3f;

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

        /// <summary>Every enabled vent (enemies check them before walking on).</summary>
        public static readonly System.Collections.Generic.List<FlameVent> Active = new System.Collections.Generic.List<FlameVent>();

        private BeatClock clock;
        private float activeUntil;
        private float glowLevel;
        private bool fading;
        private bool closed;
        // After Open(), the first burst waits for its warning beat, so a vent never fires unannounced.
        private bool warned = true;

        /// <summary>Shut: no warning, no fire, and enemies don't avoid it.</summary>
        public bool Closed => closed;

        private void Awake()
        {
            closed = startsClosed;
        }

        /// <summary>Shuts the vent: stops any fire, sparks and glow at once; nothing more until <see cref="Open"/>.</summary>
        public void Close()
        {
            closed = true;
            if (hitbox != null) hitbox.Deactivate();
            if (plume != null) plume.Clear(true);
            if (sparks != null) sparks.Clear(true);
            glowLevel = 0f;
            fading = false;
            if (glow != null) glow.intensity = 0f;
        }

        /// <summary>Starts the vent's cycle; its first burst comes after a warning beat.</summary>
        public void Open()
        {
            if (!closed) return;
            closed = false;
            warned = false;
            OpenGrate();
        }

        /// <summary>The builder's "Grate" plate hinges up on its back edge, uncovering a glowing mouth.</summary>
        private void OpenGrate()
        {
            var grate = transform.Find("Grate");
            if (grate == null || !grate.TryGetComponent(out Renderer grateRenderer)) return;
            var b = grateRenderer.bounds;

            var mouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(mouth.GetComponent<Collider>());
            mouth.name = "Mouth";
            mouth.transform.SetParent(transform, true);
            mouth.transform.position = new Vector3(b.center.x, b.min.y + 0.005f, b.center.z);
            mouth.transform.localScale = new Vector3(b.size.x * 0.95f, 0.02f, b.size.z * 0.95f);
            var mouthRenderer = mouth.GetComponent<Renderer>();
            mouthRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var source = grateRenderer.sharedMaterial;
            if (source != null)
            {
                var glowMat = new Material(source);
                glowMat.SetColor("_BaseColor", Color.black);
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", mouthGlow);
                mouthRenderer.sharedMaterial = glowMat;
            }

            var hinge = new GameObject("GrateHinge").transform;
            hinge.SetParent(transform, false);
            hinge.position = new Vector3(b.center.x, b.max.y, b.max.z);
            hinge.rotation = Quaternion.identity;
            grate.SetParent(hinge, true);
            StartCoroutine(SwingOpen(hinge));
        }

        private System.Collections.IEnumerator SwingOpen(Transform hinge)
        {
            for (float t = 0f; t < lidOpenTime; t += Time.deltaTime)
            {
                // Eased out with a little overshoot, like a heavy hatch thrown open.
                float k = t / lidOpenTime;
                float e = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
                hinge.localRotation = Quaternion.Euler(lidOpenAngle * e, 0f, 0f);
                yield return null;
            }
            hinge.localRotation = Quaternion.Euler(lidOpenAngle, 0f, 0f);
        }

        private void OnEnable()
        {
            Subscribe();
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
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

        /// <summary>Centre of the fire column (world X).</summary>
        public float CenterX => transform.position.x + (flame != null ? flame.HitboxOffset.x : 0f);
        /// <summary>Half the fire column's width.</summary>
        public float HalfWidth => flame != null ? flame.HitboxSize.x * 0.5f : 0.8f;

        /// <summary>Would a body standing at <paramref name="feetY"/> (about <paramref name="bodyHeight"/> tall) be in the column's height?</summary>
        public bool CoversHeight(float feetY, float bodyHeight)
        {
            if (flame == null) return false;
            float centre = transform.position.y + flame.HitboxOffset.y, half = flame.HitboxSize.y * 0.5f;
            return feetY < centre + half && feetY + bodyHeight > centre - half;
        }

        /// <summary>Burning now, or bursting within <paramref name="seconds"/> (from the beat clock).</summary>
        public bool BurstsWithin(float seconds)
        {
            if (hitbox != null && hitbox.IsActive) return true;
            if (closed) return false;
            if (clock == null || !clock.IsPlaying) return false;
            int next = clock.CurrentBeat + 1;
            int k = ((next - phase) % everyBeats + everyBeats) % everyBeats;
            int beatsAway = k == 0 ? 0 : everyBeats - k;
            return clock.TimeToNextBeat + beatsAway * clock.BeatDuration <= seconds;
        }

        private void HandleBeat(int beat)
        {
            if (closed) return;
            int k = ((beat - phase) % everyBeats + everyBeats) % everyBeats;
            if (k == 0)
            {
                if (warned || everyBeats == 1) Burst();
            }
            else if (k == everyBeats - 1)
            {
                warned = true;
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
