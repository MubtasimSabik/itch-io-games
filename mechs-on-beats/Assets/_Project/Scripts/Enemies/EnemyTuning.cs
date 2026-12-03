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

        [Tooltip("Show the state icon over the head (!, ?, anger, gear). Off for bosses.")]
        [SerializeField] private bool showStatusIcon = true;
        [Tooltip("Drops a health pack when killed by an on-beat finisher. Off for bosses.")]
        [SerializeField] private bool dropsHealthPack = true;
        [Tooltip("Chance (0-1) it drops a health pack however it dies, on top of the sure drop for an on-beat finisher " +
                 "(developer 2026-12-02: stage 1-2 grunts 0.15, stage 3 grunts 0.2). Needs Drops Health Pack.")]
        [SerializeField, Range(0f, 1f)] private float healthPackDropChance;

        [Header("Awareness / patrol")]
        [Tooltip("Spots the player in FRONT of it within this horizontal distance (and Sight Height vertically) while patrolling.")]
        [SerializeField] private float sightRange = 9f;
        [Tooltip("Spots the player BEHIND it only this close (it hears them). Hitting it always alerts it.")]
        [SerializeField] private float rearSightRange = 2f;
        [SerializeField] private float sightHeight = 3f;
        [Tooltip("Loses the player when they're further than this (or above Lose Height) for Lose Time seconds.")]
        [SerializeField] private float loseRange = 13f;
        [SerializeField] private float loseHeight = 5f;
        [SerializeField] private float loseTime = 2.5f;
        [Tooltip("Patrols this far either side of where it spawned.")]
        [SerializeField] private float patrolRadius = 3f;
        [Tooltip("Patrol walk speed as a share of Move Speed.")]
        [SerializeField, Range(0.1f, 1f)] private float patrolSpeedScale = 0.45f;
        [Tooltip("Pause between patrol points, min..max seconds.")]
        [SerializeField] private Vector2 patrolPause = new Vector2(0.8f, 2f);

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3f;
        [Tooltip("Speed multiplier while closing in on a spotted player (hovering and backing off stay at Move Speed).")]
        [SerializeField, Min(0.1f)] private float chaseSpeedMultiplier = 1f;
        [Tooltip("Chase with the Run animation instead of a sped-up walk.")]
        [SerializeField] private bool runWhenChasing;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float gravity = 40f;
        [Tooltip("Enemies without an attack token hover at about this distance.")]
        [SerializeField] private float holdDistance = 4f;
        [Tooltip("Ignore the player if they're more than this far above/below (e.g. up on a platform).")]
        [SerializeField] private float maxVerticalReach = 1.5f;

        [Header("Poise (developer 2026-12-02: on-beat combos stun-locked them, they never punched back)")]
        [Tooltip("Staggers it takes in a row before it breaks free (then it shrugs hits off for Armor Time and strikes back).")]
        [SerializeField, Min(1)] private int poise = 3;
        [Tooltip("Staggers further apart than this don't add up.")]
        [SerializeField] private float poiseWindow = 1.8f;
        [Tooltip("Seconds it ignores flinching after breaking free (it still takes damage).")]
        [SerializeField] private float armorTime = 1.1f;

        [Header("Jumping (developer 2026-12-02: every bot can follow the player up and across)")]
        [Tooltip("Jumps up onto platforms/ledges the player stands on, and across gaps to reach him.")]
        [SerializeField] private bool canJump = true;
        [Tooltip("Highest it will jump up (metres above its feet).")]
        [SerializeField] private float jumpHeight = 4.5f;
        [Tooltip("Farthest it will jump sideways.")]
        [SerializeField] private float jumpRange = 7f;
        [Tooltip("Seconds between jumps.")]
        [SerializeField] private float jumpCooldown = 1.2f;
        [Tooltip("Extra height above the landing spot at the top of the arc.")]
        [SerializeField] private float jumpArc = 0.9f;

        [Header("Crowd (developer request 2026-12-02: no pinning them all on one side)")]
        [Tooltip("Off (default): the player and this enemy walk through each other, so it can't be pinned or herded. On: a solid body (set pieces that must hold their spot).")]
        [SerializeField] private bool solidToPlayer;
        [Tooltip("When a nearer ally already holds this side of the player and the other side is free, walk through the player to the other side.")]
        [SerializeField] private bool flanks = true;
        [Tooltip("Seconds after a flank before this enemy may flank again (stops them flip-flopping).")]
        [SerializeField] private float flankCooldown = 3f;
        [Tooltip("Gap kept to an ally on the same side of the player (enemies don't collide with each other).")]
        [SerializeField] private float crowdSpacing = 1.4f;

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
        [Tooltip("Attacked while walking (closing in, feet moving): chance to parry instead of the roll above " +
                 "(developer 2026-12-03). Enemies that never guard (Reactive Guard Chance 0) still don't.")]
        [SerializeField, Range(0f, 1f)] private float walkingParryChance = 0.8f;
        [Tooltip("Only react to attacks started within this horizontal distance.")]
        [SerializeField] private float guardReactRange = 3f;
        [Tooltip("Can't guard again for this long after a guard ends.")]
        [SerializeField] private float guardCooldown = 1.5f;

        [Header("Reactions")]
        [SerializeField] private float staggerTime = 0.4f;
        [Tooltip("Hits and parries still stagger, but never push or launch it (the tutorial's dummy mech holds its spot).")]
        [SerializeField] private bool knockbackImmune;
        [Tooltip("Hits whose upward knockback is at least this launch the enemy into KnockedDown (juggle-able).")]
        [SerializeField] private float launchThreshold = 6f;
        [SerializeField] private float getUpTime = 0.8f;
        [Tooltip("Invulnerable from landing until it's back up (stops pinning, but swallows follow-up hits).")]
        [SerializeField] private bool knockdownInvulnerable;
        [SerializeField] private float deathLinger = 1.5f;
        [Tooltip("The body stays where it fell instead of vanishing after Death Linger (on for the bosses, developer 2026-12-02).")]
        [SerializeField] private bool keepBody;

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
        public bool ShowStatusIcon => showStatusIcon;
        public bool DropsHealthPack => dropsHealthPack;
        public float HealthPackDropChance => healthPackDropChance;
        public float SightRange => sightRange;
        public float RearSightRange => rearSightRange;
        public float SightHeight => sightHeight;
        public float LoseRange => loseRange;
        public float LoseHeight => loseHeight;
        public float LoseTime => loseTime;
        public float PatrolRadius => patrolRadius;
        public float PatrolSpeedScale => patrolSpeedScale;
        public Vector2 PatrolPause => patrolPause;
        public Color HudColor => hudColor;
        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float ChaseSpeedMultiplier => chaseSpeedMultiplier;
        public bool RunWhenChasing => runWhenChasing;
        public float Acceleration => acceleration;
        public float Gravity => gravity;
        public float HoldDistance => holdDistance;
        public float MaxVerticalReach => maxVerticalReach;
        public int Poise => poise;
        public float PoiseWindow => poiseWindow;
        public float ArmorTime => armorTime;
        public bool CanJump => canJump;
        public float JumpHeight => jumpHeight;
        public float JumpRange => jumpRange;
        public float JumpCooldown => jumpCooldown;
        public float JumpArc => jumpArc;
        public bool SolidToPlayer => solidToPlayer;
        public bool Flanks => flanks;
        public float FlankCooldown => flankCooldown;
        public float CrowdSpacing => crowdSpacing;
        public EnemyAttackOption[] Attacks => attacks;
        public float MinWindup => minWindup;
        public float FallbackWindup => fallbackWindup;
        public float AttackCooldown => attackCooldown;
        public float BlockDuration => blockDuration;
        public float ReactiveGuardChance => reactiveGuardChance;
        public float ReactiveParryShare => reactiveParryShare;
        public float WalkingParryChance => walkingParryChance;
        public float GuardReactRange => guardReactRange;
        public float GuardCooldown => guardCooldown;
        public float StaggerTime => staggerTime;
        public bool KnockbackImmune => knockbackImmune;
        public float LaunchThreshold => launchThreshold;
        public float GetUpTime => getUpTime;
        public bool KnockdownInvulnerable => knockdownInvulnerable;
        public float DeathLinger => deathLinger;
        public bool KeepBody => keepBody;
        public float PushTolerance => pushTolerance;
        public float PushContactDistance => pushContactDistance;
        public Vector2 ShoveVelocity => shoveVelocity;
        public float ShoveStun => shoveStun;

#if UNITY_EDITOR
        public void EditorSetAttacks(EnemyAttackOption[] options) => attacks = options;
#endif
    }
}
