using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Everything about how one enemy type moves, attacks and reacts. Editable in Play mode.</summary>
    [CreateAssetMenu(menuName = "NRB/Enemy Tuning", fileName = "EnemyTuning")]
    public class EnemyTuning : ScriptableObject
    {
        [Header("Stats")]
        [Tooltip("Shown on the enemy health bar.")]
        [SerializeField] private string displayName = "GRUNT";
        [Tooltip("Name and health bar colour on the HUD; match the body colour so the player knows who's who.")]
        [SerializeField] private Color hudColor = new Color(1f, 0.17f, 0.84f);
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

        [Header("Guard (block / parry)")]
        [Tooltip("How long a block is held once raised.")]
        [SerializeField] private float blockDuration = 0.6f;
        [Tooltip("PLACEHOLDER until the AI pass: chance to react when the player starts an attack within reach. 0 = never.")]
        [SerializeField, Range(0f, 1f)] private float reactiveGuardChance = 0.3f;
        [Tooltip("PLACEHOLDER: of those reactions, the share that are parries (the rest are blocks).")]
        [SerializeField, Range(0f, 1f)] private float reactiveParryShare = 0.5f;
        [Tooltip("Only react to attacks started within this horizontal distance.")]
        [SerializeField] private float guardReactRange = 3f;
        [Tooltip("Can't guard again for this long after a guard ends.")]
        [SerializeField] private float guardCooldown = 1.5f;

        [Header("Reactions")]
        [SerializeField] private float staggerTime = 0.4f;
        [Tooltip("Hits whose upward knockback is at least this launch the enemy into KnockedDown (juggle-able).")]
        [SerializeField] private float launchThreshold = 6f;
        [SerializeField] private float getUpTime = 0.8f;
        [Tooltip("Invulnerable from landing until it's back up (stops pinning, but swallows follow-up hits).")]
        [SerializeField] private bool knockdownInvulnerable;
        [SerializeField] private float deathLinger = 1.5f;

        [Header("Shove (player walking into it)")]
        [Tooltip("The player can push this enemy by walking/running into it for this long before it shoves back.")]
        [SerializeField] private float pushTolerance = 1f;
        [Tooltip("Counts as being pushed when the player is this close (horizontal) and moving toward it.")]
        [SerializeField] private float pushContactDistance = 1.3f;
        [Tooltip("Velocity given to the player by the shove (x away from the enemy, y up).")]
        [SerializeField] private Vector2 shoveVelocity = new Vector2(9f, 3f);
        [Tooltip("How long the shoved player loses control (no damage).")]
        [SerializeField] private float shoveStun = 0.35f;

        public string DisplayName => displayName;
        public Color HudColor => hudColor;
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
        public float BlockDuration => blockDuration;
        public float ReactiveGuardChance => reactiveGuardChance;
        public float ReactiveParryShare => reactiveParryShare;
        public float GuardReactRange => guardReactRange;
        public float GuardCooldown => guardCooldown;
        public float StaggerTime => staggerTime;
        public float LaunchThreshold => launchThreshold;
        public float GetUpTime => getUpTime;
        public bool KnockdownInvulnerable => knockdownInvulnerable;
        public float DeathLinger => deathLinger;
        public float PushTolerance => pushTolerance;
        public float PushContactDistance => pushContactDistance;
        public Vector2 ShoveVelocity => shoveVelocity;
        public float ShoveStun => shoveStun;

#if UNITY_EDITOR
        public void EditorSetAttacks(EnemyAttackOption[] options) => attacks = options;
#endif
    }
}
