using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Global part of the hit feel stack: hit-stop and screen shake for every hit. Per-target parts
    /// (knockback, flash) live on the target. Spark VFX and the on-beat chromatic pulse join on Day 4.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        [SerializeField] private FeelTuning feel;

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

        // Parries get their own, heavier punctuation; on-beat ones hit harder still.
        private void OnParry(DamageInfo info, bool onBeat)
        {
            if (feel == null) return;
            float scale = onBeat ? 1.6f : 1f;
            if (HitStop.Instance != null) HitStop.Instance.Request(feel.ParryHitStop * scale);
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(feel.ParryShake * scale);
        }

        private static void OnHit(DamageInfo info)
        {
            if (HitStop.Instance != null) HitStop.Instance.Request(info.HitStop);
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(info.ShakeTrauma);
        }
    }
}
