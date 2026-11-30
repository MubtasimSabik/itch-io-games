using System;
using NeonRhythmBrawl.Combat;

namespace NeonRhythmBrawl.Core
{
    /// <summary>Cross-system signals. Listeners (feedback, UI, audio) subscribe; nobody needs a reference to anybody.</summary>
    public static class GameEvents
    {
        public static event Action<DamageInfo> OnHit;
        /// <summary>The defeated enemy's GameObject (spawners recycle it).</summary>
        public static event Action<UnityEngine.GameObject> OnEnemyKilled;
        public static event Action OnPlayerDied;

        public static void RaiseHit(in DamageInfo info) => OnHit?.Invoke(info);
        public static void RaiseEnemyKilled(UnityEngine.GameObject enemy) => OnEnemyKilled?.Invoke(enemy);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
    }
}
