using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Hit VFX from GameEvents. Each effect is one world-space ParticleSystem that is never moved: hits call
    /// Emit() with a position and colour, so the particle system itself is the pool (no instantiation, no GC).
    /// Flash = flipbook spark, debris = a burst of hot metal sparks thrown out, ring = shockwave on on-beat
    /// hits/parries. Warm metal colours (the robots are metal); on-beat hits burn brighter and bigger.
    /// </summary>
    public class HitSparks : MonoBehaviour
    {
        [SerializeField] private ParticleSystem flash;
        [SerializeField] private ParticleSystem debris;
        [SerializeField] private ParticleSystem ring;

        [Header("Colours (HDR via the material's intensity)")]
        [SerializeField] private Color hitColor = new Color(1f, 0.55f, 0.12f);
        [SerializeField] private Color onBeatColor = new Color(1f, 0.92f, 0.6f);
        [SerializeField] private Color guardColor = new Color(0.75f, 0.8f, 0.9f);

        [Header("Sizes")]
        [SerializeField] private float flashSize = 1.4f;
        [SerializeField] private float onBeatSizeMultiplier = 1.5f;
        [SerializeField] private int debrisCount = 8;
        [SerializeField] private int onBeatDebrisCount = 16;
        [SerializeField] private float ringSize = 2.5f;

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
            Color color = info.Blocked ? guardColor : info.OnBeat ? onBeatColor : hitColor;
            float size = flashSize * (info.OnBeat ? onBeatSizeMultiplier : info.Blocked ? 0.7f : 1f);

            Emit(flash, info.Point, color, size, 1);
            Emit(debris, info.Point, color, -1f, info.OnBeat ? onBeatDebrisCount : info.Blocked ? debrisCount / 2 : debrisCount);
            if (info.OnBeat) Emit(ring, info.Point, color, ringSize, 1);
        }

        private void OnParry(DamageInfo info, bool onBeat)
        {
            Emit(flash, info.Point, onBeatColor, flashSize * 1.3f, 1);
            Emit(debris, info.Point, onBeatColor, -1f, onBeatDebrisCount);
            Emit(ring, info.Point, onBeat ? onBeatColor : guardColor, ringSize * (onBeat ? 1.3f : 1f), 1);
        }

        private static void Emit(ParticleSystem system, Vector3 position, Color color, float size, int count)
        {
            if (system == null || count <= 0) return;
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = color,
                applyShapeToPosition = true,
            };
            if (size > 0f) p.startSize = size;
            system.Emit(p, count);
        }
    }
}
