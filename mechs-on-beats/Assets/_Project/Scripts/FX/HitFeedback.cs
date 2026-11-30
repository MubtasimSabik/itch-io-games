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
        private void OnEnable() => GameEvents.OnHit += OnHit;
        private void OnDisable() => GameEvents.OnHit -= OnHit;

        private static void OnHit(DamageInfo info)
        {
            if (HitStop.Instance != null) HitStop.Instance.Request(info.HitStop);
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(info.ShakeTrauma);
        }
    }
}
