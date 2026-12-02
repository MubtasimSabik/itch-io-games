using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Physics shell around the enemy FSM (Approach → Telegraph → Attack, Stagger, KnockedDown, Dead).
    /// Moves on the XY plane like the player, takes hits through its Hurtbox, and asks the
    /// AttackTokenManager before swinging so only a couple of enemies attack at once.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(Health))]
    public class EnemyController : MonoBehaviour, IHitReceiver, IDebugStateSource, IParryable
    {
        [SerializeField] private EnemyTuning tuning;
        [SerializeField] private Transform visual;
        [SerializeField] private AnimationDriver animationDriver;
        [SerializeField] private Hitbox hitbox;
        [SerializeField] private Hurtbox hurtbox;
        [SerializeField] private TelegraphIndicator telegraph;
        [SerializeField] private LayerMask groundMask;
        [Tooltip("Shared block/parry rules (parry window, block damage, parry stun).")]
        [SerializeField] private FeelTuning feel;

        private Health health;
        private Transform target;

        public EnemyTuning Tuning => tuning;
        public string DisplayName => tuning.DisplayName;
        public Color HudColor => tuning.HudColor;
        public Rigidbody Body { get; private set; }
        public AnimationDriver Animation => animationDriver;
        public Hitbox Hitbox => hitbox;
        public Hurtbox Hurtbox => hurtbox;
        public TelegraphIndicator Telegraph => telegraph;
        public StateMachine<EnemyController> Machine { get; private set; }

        public EnemyApproachState Approach { get; private set; }
        public EnemyTelegraphState TelegraphState { get; private set; }
        public EnemyAttackState Attack { get; private set; }
        public EnemyStaggerState Stagger { get; private set; }
        public EnemyKnockedDownState KnockedDown { get; private set; }
        public EnemyDeadState Dead { get; private set; }
        public EnemyBlockState Block { get; private set; }
        public EnemyParryState Parry { get; private set; }

        public float ParryWindow => feel != null ? feel.ParryWindow : 0.15f;
        public float GuardStanceStraighten => feel != null ? feel.GuardStanceStraighten : 1f;
        public float ParryDuration => feel != null ? feel.ParryDuration : 0.43f;
        public float ParryClipStart => feel != null ? feel.ParryClipStart : 0f;

        /// <summary>How long the current Stagger lasts (normal hit or being parried).</summary>
        public float StunDuration { get; private set; }
        private float nextGuardTime;

        public bool IsGrounded { get; private set; }
        public int Facing { get; private set; } = -1;
        public void SetFacing(int direction) => Facing = direction >= 0 ? 1 : -1;

        public EnemyPatrolState Patrol { get; private set; }
        /// <summary>Has seen the player and is fighting them (false while patrolling).</summary>
        public bool Aware { get; private set; }
        /// <summary>Patrol centre: where it spawned.</summary>
        public float HomeX { get; private set; }
        private float spottedAt = -100f;
        private float lostAt = -100f;
        private float outOfSightFor;
        /// <summary>Earliest Time.time this enemy may start another attack.</summary>
        public float NextAttackTime { get; set; }
        public Vector2 LastKnockback { get; private set; }
        /// <summary>Velocity the body is thrown with on death (set before damage, since dying happens inside it).</summary>
        public Vector2 DeathLaunch { get; private set; }
        /// <summary>The move this enemy will use next; chosen ahead so Approach knows how close to get.</summary>
        public EnemyAttackOption NextAttack { get; private set; }
        public bool HasTarget => target != null;
        public string DebugStateName => Machine != null ? Machine.CurrentStateName : "-";

        /// <summary>Signed horizontal distance to the player (positive = player is to the right).</summary>
        public float TargetDx => target != null ? target.position.x - Body.position.x : 0f;
        public float TargetDy => target != null ? target.position.y - Body.position.y : 0f;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            health = GetComponent<Health>();
            Body.useGravity = false;
            Body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            // Enemies fight on the floor; letting them pass through one-way platforms stops launched
            // enemies from snagging on platform undersides.
            int oneWay = LayerMask.NameToLayer("OneWay");
            if (oneWay >= 0) Physics.IgnoreLayerCollision(gameObject.layer, oneWay, true);
            // Enemies pass through each other: crowds spread by their AI (spacing, flanking), not by shoving bodies.
            Physics.IgnoreLayerCollision(gameObject.layer, gameObject.layer, true);

            health.SetMax(tuning.MaxHealth);
            health.Died += OnDied;

            Machine = new StateMachine<EnemyController>(this);
            Approach = new EnemyApproachState(this, Machine);
            Patrol = new EnemyPatrolState(this, Machine);
            TelegraphState = new EnemyTelegraphState(this, Machine);
            Attack = new EnemyAttackState(this, Machine);
            Stagger = new EnemyStaggerState(this, Machine);
            KnockedDown = new EnemyKnockedDownState(this, Machine);
            Dead = new EnemyDeadState(this, Machine);
            Block = new EnemyBlockState(this, Machine);
            Parry = new EnemyParryState(this, Machine);
            if (animationDriver != null) Machine.StateChanged += animationDriver.HandleStateChanged;
            PickNextAttack();
        }

        /// <summary>Weighted roll over the moveset (e.g. grunt: mostly punches, some kicks).</summary>
        public void PickNextAttack()
        {
            var options = tuning.Attacks;
            int index = options != null && options.Length > 0 ? WeightedPick.Index(options, Random.value) : -1;
            NextAttack = index >= 0 ? options[index] : null;
        }

        private PlayerController targetPlayer;
        private float pushedFor;
        private Collider ownCollider;
        private Collider playerCollider;

        /// <summary>
        /// Leaps pass over the player instead of landing on their head. Unless the tuning makes this enemy solid to the
        /// player, it never collides with him anyway (so it can't be pinned), and restoring keeps it that way.
        /// </summary>
        public void SetIgnorePlayerCollision(bool ignore)
        {
            if (ownCollider == null) ownCollider = GetComponent<Collider>();
            if (playerCollider == null && targetPlayer != null) playerCollider = targetPlayer.GetComponent<Collider>();
            if (ownCollider != null && playerCollider != null)
                Physics.IgnoreCollision(ownCollider, playerCollider, ignore || !tuning.SolidToPlayer);
        }

        /// <summary>The side of the player this enemy is heading for while flanking (+1 right, -1 left), 0 when not flanking.</summary>
        public int FlankSide { get; set; }

        public float TargetX => target != null ? target.position.x : Body.position.x;

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerController>();
            targetPlayer = player;
            if (player != null) target = player.transform;
            SetIgnorePlayerCollision(false); // applies SolidToPlayer
            HomeX = Body.position.x;
            Machine.ChangeState(Patrol);
        }

        /// <summary>Enemies with their AI running (dormant ones are disabled, so not listed). The camera frames fights from it.</summary>
        public static readonly System.Collections.Generic.List<EnemyController> Active = new System.Collections.Generic.List<EnemyController>();

        public bool IsDead => health != null && health.IsDead;

        private void OnEnable()
        {
            GameEvents.OnPlayerAttackStarted += OnPlayerAttackStarted;
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
            GameEvents.OnPlayerAttackStarted -= OnPlayerAttackStarted;
            ReleaseToken();
        }

        // ---------- Guard ----------

        /// <summary>Starts a parry if free to (not mid-attack, stunned or down). For the AI to call.</summary>
        public bool TryParry() => TryGuard(Parry, ParryDuration);

        /// <summary>Raises a block if free to. For the AI to call.</summary>
        public bool TryBlock() => TryGuard(Block, tuning.BlockDuration);

        private bool TryGuard(IState guardState, float duration)
        {
            var current = Machine.CurrentState;
            bool free = current == Approach || current == TelegraphState;
            if (!free || !IsGrounded || Time.time < nextGuardTime) return false;
            ReleaseToken();
            Machine.ChangeState(guardState);
            nextGuardTime = Time.time + duration + tuning.GuardCooldown;
            return true;
        }

        // PLACEHOLDER reaction until the AI pass: sometimes guard when the player swings nearby.
        private void OnPlayerAttackStarted(Vector3 playerPosition)
        {
            if (!Aware || tuning.ReactiveGuardChance <= 0f) return;
            if (Mathf.Abs(playerPosition.x - Body.position.x) > tuning.GuardReactRange) return;
            if (Random.value >= tuning.ReactiveGuardChance) return;
            if (Random.value < tuning.ReactiveParryShare) TryParry();
            else TryBlock();
        }

        /// <summary>The player parried our strike: stunned, longer if they nailed the beat.</summary>
        public void OnParried(bool onBeat)
        {
            LastKnockback = tuning.KnockbackImmune ? Vector2.zero
                : new Vector2(-Facing * (feel != null ? feel.ParryKnockback : 2f), 0f);
            StunDuration = feel != null ? feel.ParryStun * (onBeat ? feel.OnBeatParryStunMultiplier : 1f) : tuning.StaggerTime * 2f;
            Machine.ChangeState(Stagger);
        }

        private void Update()
        {
            if (GamePause.IsPaused) return;
            UpdateAwareness(Time.deltaTime);
            Machine.Tick(Time.deltaTime);
            UpdatePushBack(Time.deltaTime);
            UpdateStatusIcon();
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, Facing > 0 ? 90f : -90f, 0f);
        }

        private void FixedUpdate()
        {
            UpdateGround();
            Machine.FixedTick(Time.fixedDeltaTime);
        }

        /// <summary>Brings a pooled enemy back to life at a position.</summary>
        public void Respawn(Vector3 position)
        {
            gameObject.SetActive(true);
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            health.Refill();
            hurtbox.Invulnerable = false;
            NextAttackTime = Time.time + tuning.AttackCooldown;
            HomeX = position.x;
            Aware = false;
            lostAt = -100f;
            Machine.ChangeState(Patrol);
        }

        // ---------- Awareness ----------

        /// <summary>Spots the player (seen, or hit by them): shows the ! and starts fighting.</summary>
        public void BecomeAware()
        {
            if (Aware) return;
            Aware = true;
            spottedAt = Time.time;
            outOfSightFor = 0f;
            if (Machine.CurrentState == Patrol) Machine.ChangeState(Approach);
        }

        private void LoseTarget()
        {
            Aware = false;
            lostAt = Time.time;
            ReleaseToken();
            Machine.ChangeState(Patrol);
        }

        private void UpdateAwareness(float dt)
        {
            if (targetPlayer == null || health.IsDead) return;
            float dx = Mathf.Abs(TargetDx), dy = Mathf.Abs(TargetDy);
            if (!Aware)
            {
                // Looks the way it's facing: far in front, only very close behind (it hears you).
                bool inFront = TargetDx * Facing >= 0f;
                float range = inFront ? tuning.SightRange : tuning.RearSightRange;
                if (Machine.CurrentState == Patrol && dx <= range && dy <= tuning.SightHeight) BecomeAware();
                return;
            }
            // Only give up while just chasing; mid-attack or reeling it stays engaged.
            bool gone = dx > tuning.LoseRange || dy > tuning.LoseHeight;
            outOfSightFor = gone && Machine.CurrentState == Approach ? outOfSightFor + dt : 0f;
            if (outOfSightFor >= tuning.LoseTime) LoseTarget();
        }

        /// <summary>! for a moment after spotting, then anger (gear when low), ? after losing them; none for bosses.</summary>
        private void UpdateStatusIcon()
        {
            if (telegraph == null) return;
            if (!tuning.ShowStatusIcon || feel == null || health.IsDead)
            {
                telegraph.Hide();
                return;
            }
            Texture2D icon = null;
            if (Aware)
            {
                if (Time.time - spottedAt < feel.SpottedIconTime) icon = feel.SpottedIcon;
                else if (health.Normalized <= feel.LowHealthFraction) icon = feel.LowHealthIcon;
                else icon = feel.FightingIcon;
            }
            else if (Time.time - lostAt < feel.LostIconTime)
            {
                icon = feel.LostIcon;
            }
            telegraph.SetIcon(icon, tuning.HudColor);
        }

        // ---------- Helpers for states ----------

        public void FaceTarget()
        {
            float dx = TargetDx;
            if (Mathf.Abs(dx) > 0.05f) Facing = dx > 0f ? 1 : -1;
        }

        public void MoveHorizontal(float targetSpeed, float dt)
        {
            var v = Body.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, targetSpeed, tuning.Acceleration * dt);
            Body.linearVelocity = v;
        }

        public void ApplyGravity(float dt)
        {
            var v = Body.linearVelocity;
            v.y -= tuning.Gravity * dt;
            Body.linearVelocity = v;
        }

        public bool TryAcquireToken()
        {
            var tokens = AttackTokenManager.Instance;
            return tokens == null || tokens.TryAcquire(this);
        }

        public void ReleaseToken()
        {
            var tokens = AttackTokenManager.Instance;
            if (tokens != null) tokens.Release(this);
        }

        // ---------- Taking hits ----------

        public HitResult ReceiveHit(in DamageInfo info)
        {
            var current = Machine.CurrentState;
            var mode = current == Parry ? GuardMode.Parry : current == Block ? GuardMode.Block : GuardMode.None;
            BecomeAware(); // hit from behind or while patrolling: it knows now
            float attackerDx = info.Attacker.position.x - Body.position.x;
            float window = feel != null ? feel.ParryWindow : 0.15f;
            var result = GuardRules.Resolve(mode, Facing, attackerDx, mode == GuardMode.Parry ? Parry.Age : 0f, window);
            if (result == HitResult.Parried) return result;
            if (result == HitResult.Blocked)
            {
                DeathLaunch = new Vector2(-Facing * 3f, 2f);
                health.Damage(info.Damage * (feel != null ? feel.BlockDamageMultiplier : 0.2f));
                Body.linearVelocity = new Vector3(-Facing * (feel != null ? feel.BlockPushback : 3f), Body.linearVelocity.y, 0f);
                return result;
            }

            LastKnockback = tuning.KnockbackImmune ? Vector2.zero : info.Knockback;
            DeathLaunch = KillLaunchFor(info);
            health.Damage(info.Damage);
            StunDuration = tuning.StaggerTime;
            if (health.IsDead) return HitResult.Hit; // OnDied switched to Dead

            // Face the attacker so stagger/launch read as a reaction to the hit.
            float dx = info.Attacker.position.x - Body.position.x;
            if (Mathf.Abs(dx) > 0.05f) Facing = dx > 0f ? 1 : -1;

            bool launch = !tuning.KnockbackImmune && (info.Knockback.y >= tuning.LaunchThreshold || !IsGrounded);
            Machine.ChangeState(launch ? (IState)KnockedDown : Stagger);
            return HitResult.Hit;
        }

        /// <summary>
        /// Killing blows: on beat OR in a combo, thrown back (killLaunch); on beat AND in a combo, sent flying
        /// (superKillLaunch); otherwise the hit's own knockback.
        /// </summary>
        private Vector2 KillLaunchFor(in DamageInfo info)
        {
            if (feel == null || !(info.OnBeat || info.InCombo)) return info.Knockback;
            float dir = Mathf.Abs(info.Knockback.x) > 0.01f ? Mathf.Sign(info.Knockback.x)
                : Mathf.Sign(Body.position.x - info.Attacker.position.x);
            var launch = info.OnBeat && info.InCombo ? feel.SuperKillLaunch : feel.KillLaunch;
            return new Vector2(dir * launch.x, launch.y);
        }

        /// <summary>
        /// The player can shoulder this enemy along by walking into it, but only for PushTolerance: then it swings
        /// its parry and shoves the player back (no damage). Only while it's free (approaching / holding).
        /// </summary>
        private void UpdatePushBack(float dt)
        {
            if (targetPlayer == null || Machine.CurrentState != Approach || !IsGrounded)
            {
                pushedFor = 0f;
                return;
            }
            float dx = Body.position.x - targetPlayer.Body.position.x; // + when the enemy is to the player's right
            bool moving = targetPlayer.Machine.CurrentState == targetPlayer.Walk || targetPlayer.Machine.CurrentState == targetPlayer.Run;
            bool pushing = moving && Mathf.Abs(dx) <= tuning.PushContactDistance
                           && Mathf.Abs(Body.position.y - targetPlayer.Body.position.y) < 1f
                           && targetPlayer.Input.MoveX * dx > 0f;
            pushedFor = pushing ? pushedFor + dt : 0f;
            if (pushedFor < tuning.PushTolerance) return;

            pushedFor = 0f;
            FaceTarget();
            Machine.ChangeState(Parry); // the parry swing doubles as the shove animation
            float away = dx > 0f ? -1f : 1f;
            var shove = tuning.ShoveVelocity;
            targetPlayer.Shove(new Vector2(away * shove.x, shove.y), tuning.ShoveStun);
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(0.2f);
        }

        private void OnDied()
        {
            Machine.ChangeState(Dead);
        }

        /// <summary>Re-checks the ground now (for an enemy whose FixedUpdate is off, e.g. a dormant one being hit).</summary>
        public void RefreshGround() => UpdateGround();

        private void UpdateGround()
        {
            IsGrounded = false;
            if (Body.linearVelocity.y > 0.1f) return;
            IsGrounded = Physics.Raycast(Body.position + Vector3.up * 0.1f, Vector3.down, 0.2f, groundMask,
                QueryTriggerInteraction.Ignore);
        }
    }
}
