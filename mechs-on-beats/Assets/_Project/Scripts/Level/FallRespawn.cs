using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// A pit trigger. A player who falls in is put back at the respawn point, losing <see cref="damage"/> health (0 in
    /// the tutorial; if the fall would kill him, the stage's death flow runs instead). An enemy that falls in dies, so
    /// knocking grunts off a roof is a kill (and its fight can still be cleared).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FallRespawn : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [Tooltip("Health the player loses for falling in (0 = none).")]
        [SerializeField, Min(0f)] private float damage;

        /// <summary>The player fell in and was put back (the tutorial teaches the running jump after a miss).</summary>
        public event System.Action Respawned;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null) return;

            if (body.TryGetComponent(out EnemyController enemy))
            {
                if (!enemy.IsDead && enemy.TryGetComponent(out Health enemyHealth)) enemyHealth.Damage(enemyHealth.Max * 10f);
                return;
            }

            if (!body.TryGetComponent(out PlayerController player) || respawnPoint == null) return;
            var health = player.Health;
            if (damage > 0f && health != null)
            {
                if (health.Current <= damage && !health.CannotDie)
                {
                    health.Damage(damage);
                    GameEvents.RaisePlayerDied(); // the stage restarts through its fade
                    return;
                }
                health.Damage(damage);
            }
            player.Body.position = respawnPoint.position;
            player.transform.position = respawnPoint.position;
            player.Body.linearVelocity = Vector3.zero;
            Respawned?.Invoke();
        }
    }
}
