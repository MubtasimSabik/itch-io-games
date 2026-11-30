using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Everything about how one enemy type moves, attacks and reacts. Editable in Play mode.</summary>
    [CreateAssetMenu(menuName = "NRB/Enemy Tuning", fileName = "EnemyTuning")]
    public class EnemyTuning : ScriptableObject
    {
        [Header("Stats")]
        [SerializeField] private float maxHealth = 60f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float gravity = 40f;
        [Tooltip("Enemies without an attack token hover at about this distance.")]
        [SerializeField] private float holdDistance = 4f;
        [Tooltip("Ignore the player if they're more than this far above/below (e.g. up on a platform).")]
        [SerializeField] private float maxVerticalReach = 1.5f;

        [Header("Moveset (beat-synced)")]
        [Tooltip("Moves picked by weight. Each has its own range, damage and auto-detected impact frame.")]
        [SerializeField] private EnemyAttackOption[] attacks = new EnemyAttackOption[0];
        [Tooltip("Minimum telegraph length in seconds; the strike lands on the first beat at least this far away.")]
        [SerializeField] private float minWindup = 0.45f;
        [Tooltip("Telegraph length when the music isn't playing.")]
        [SerializeField] private float fallbackWindup = 0.6f;
        [SerializeField] private float attackCooldown = 1.2f;

        [Header("Reactions")]
        [SerializeField] private float staggerTime = 0.4f;
        [Tooltip("Hits whose upward knockback is at least this launch the enemy into KnockedDown (juggle-able).")]
        [SerializeField] private float launchThreshold = 6f;
        [SerializeField] private float getUpTime = 0.8f;
        [SerializeField] private float deathLinger = 1.5f;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float Acceleration => acceleration;
        public float Gravity => gravity;
        public float HoldDistance => holdDistance;
        public float MaxVerticalReach => maxVerticalReach;
        public EnemyAttackOption[] Attacks => attacks;
        public float MinWindup => minWindup;
        public float FallbackWindup => fallbackWindup;
        public float AttackCooldown => attackCooldown;
        public float StaggerTime => staggerTime;
        public float LaunchThreshold => launchThreshold;
        public float GetUpTime => getUpTime;
        public float DeathLinger => deathLinger;

#if UNITY_EDITOR
        public void EditorSetAttacks(EnemyAttackOption[] options) => attacks = options;
#endif
    }
}
