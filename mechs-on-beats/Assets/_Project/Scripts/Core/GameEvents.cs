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
        /// <summary>A hit was parried; bool = parry landed on the beat.</summary>
        public static event Action<DamageInfo, bool> OnParry;
        /// <summary>The player started a ground or air attack (enemies may react, e.g. guard).</summary>
        public static event Action<UnityEngine.Vector3> OnPlayerAttackStarted;

        public static void RaiseHit(in DamageInfo info) => OnHit?.Invoke(info);
        public static void RaiseEnemyKilled(UnityEngine.GameObject enemy) => OnEnemyKilled?.Invoke(enemy);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
        public static void RaiseParry(in DamageInfo info, bool onBeat) => OnParry?.Invoke(info, onBeat);
        public static void RaisePlayerAttackStarted(UnityEngine.Vector3 position) => OnPlayerAttackStarted?.Invoke(position);
    }
}
