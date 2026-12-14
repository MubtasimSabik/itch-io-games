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
        public EnemyJumpState JumpState { get; private set; }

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
            // One-way platforms: solid from above only, per platform (UpdateOneWayCollisions), like the player's, so
            // enemies can stand on them and jump up through them (they used to ignore them).
            oneWayLayer = LayerMask.NameToLayer("OneWay");
            if (oneWayLayer >= 0)
            {
                oneWayMask = 1 << oneWayLayer;
                groundMask |= oneWayMask;
            }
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
            JumpState = new EnemyJumpState(this, Machine);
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
            if (stunStars == null)
            {
                float height = telegraph != null ? telegraph.transform.position.y - transform.position.y - 0.35f
                    : GetComponent<CapsuleCollider>().height + 0.3f;
                // The stun shows as a spinning star on the status indicator; keep only the recoil lean here.
                stunStars = StunStars.Create(transform, height, visual, showStars: false);
            }
            HomeX = Body.position.x;
            Machine.ChangeState(Patrol);
        }

        /// <summary>Enemies with their AI running (dormant ones are disabled, so not listed). The camera frames fights from it.</summary>
        public static readonly System.Collections.Generic.List<EnemyController> Active = new System.Collections.Generic.List<EnemyController>();

        public bool IsDead => health != null && health.IsDead;

        private int staggersInRow;
        private float lastStaggerTime = -10f;
        private float armorUntil;
        private StunStars stunStars;
        /// <summary>Shrugging hits off after breaking free of a stun-lock.</summary>
        public bool Armored => Time.time < armorUntil;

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

        private const float WalkingSpeedThreshold = 0.3f;

        // PLACEHOLDER reaction until the AI pass: sometimes guard when the player swings nearby.
        private void OnPlayerAttackStarted(Vector3 playerPosition)
        {
            if (!Aware || tuning.ReactiveGuardChance <= 0f) return;
            if (Mathf.Abs(playerPosition.x - Body.position.x) > tuning.GuardReactRange) return;
            // Caught walking in: mostly parries, so walking up to a grunt and swinging is risky.
            if (Machine.CurrentState == Approach && IsGrounded && Mathf.Abs(Body.linearVelocity.x) > WalkingSpeedThreshold)
            {
                if (Random.value < tuning.WalkingParryChance) TryParry();
                return;
            }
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
            if (StoryLock.Active)
            {
                HoldForStory();
                return;
            }
            if (heldForStory) ResumeAfterStory();
            if (stunStars != null) stunStars.Shown = Machine.CurrentState == Stagger;
            UpdateAwareness(Time.deltaTime);
            Machine.Tick(Time.deltaTime);
            UpdatePushBack(Time.deltaTime);
            UpdateStatusIcon();
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, Facing > 0 ? 90f : -90f, 0f);
        }

        private void FixedUpdate()
        {
            UpdateOneWayCollisions();
            UpdateGround();
            if (heldForStory)
            {
                // Standing still (gravity still applies, so one caught mid-air lands).
                MoveHorizontal(0f, Time.fixedDeltaTime * 4f);
                ApplyGravity(Time.fixedDeltaTime);
                return;
            }
            Machine.FixedTick(Time.fixedDeltaTime);
        }

        // ---------- Cutscenes ----------

        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private bool heldForStory;

        /// <summary>
        /// A cutscene has the player (StoryLock): drop any attack or guard, stand idle and wait. Reeling, downed
        /// and dead enemies finish what they're doing first.
        /// </summary>
        private void HoldForStory()
        {
            if (heldForStory) return;
            var state = Machine.CurrentState;
            if (state == Dead || state == KnockedDown || state == Stagger || state == JumpState) return;
            heldForStory = true;
            if (Hitbox != null) Hitbox.Deactivate();
            ReleaseToken();
            SetIgnorePlayerCollision(false);
            if (state != Approach && state != Patrol) Machine.ChangeState(Approach);
            if (animationDriver != null) animationDriver.Play(IdleStateHash, 0.2f);
        }

        private void ResumeAfterStory()
        {
            heldForStory = false;
            // Re-enter its state so it picks its animation back up; a fresh attack waits a moment.
            NextAttackTime = Mathf.Max(NextAttackTime, Time.time + 0.6f);
            Machine.ChangeState(Machine.CurrentState);
        }

        /// <summary>Brings a pooled enemy back to life at a position.</summary>
        public void Respawn(Vector3 position)
        {
            gameObject.SetActive(true);
            // A kept body (a boss) was frozen and its AI switched off when it died.
            enabled = true;
            Body.isKinematic = false;
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            health.Refill();
            hurtbox.Invulnerable = false;
            if (Hitbox != null) Hitbox.Deactivate();
            staggersInRow = 0;
            armorUntil = 0f;
            pushedFor = 0f;
            FlankSide = 0;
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

        /// <summary>Once aware it never gives up on the player (Gauntlet: every enemy is fully aggro, 2026-12-03).</summary>
        public bool NeverLosesTarget { get; set; }

        /// <summary>
        /// Back to fighting after a script moved it with its AI off (Stage 4's Leela leaping down from her lift):
        /// aware, closing in, a fresh attack waits a moment.
        /// </summary>
        public void ResumeFighting()
        {
            if (Hitbox != null) Hitbox.Deactivate();
            SetIgnorePlayerCollision(false);
            UpdateGround();
            Aware = true;
            spottedAt = Time.time;
            outOfSightFor = 0f;
            NextAttackTime = Mathf.Max(NextAttackTime, Time.time + 0.6f);
            Machine.ChangeState(Approach);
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
            if (outOfSightFor >= tuning.LoseTime && !NeverLosesTarget) LoseTarget();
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
            if (Machine.CurrentState == Stagger && feel.StunnedIcon != null)
            {
                telegraph.SetIcon(feel.StunnedIcon, tuning.HudColor, spin: true);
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

        /// <summary>
        /// Keeps a walking enemy out of the flame vents: it waits at the edge rather than step
        /// into a column that would burst before it's across, and hurries out of one that's about to burst. Returns the
        /// speed to use instead of <paramref name="targetSpeed"/>. Fire still hurts it if it's caught (knocked in,
        /// mid-attack).
        /// </summary>
        public float AvoidFire(float targetSpeed)
        {
            var vents = NeonRhythmBrawl.Level.FlameVent.Active;
            if (vents.Count == 0 || !IsGrounded) return targetSpeed;
            Vector3 pos = Body.position;
            float escape = tuning.MoveSpeed * tuning.ChaseSpeedMultiplier;
            for (int i = 0; i < vents.Count; i++)
            {
                var vent = vents[i];
                if (vent == null || !vent.CoversHeight(pos.y, 1.6f)) continue;
                float reach = vent.HalfWidth + FireMargin;
                float dx = pos.x - vent.CenterX;
                if (Mathf.Abs(dx) < reach)
                {
                    // Standing in it: get out by the nearer side if it's going to burst before it could.
                    float exitTime = (reach - Mathf.Abs(dx)) / Mathf.Max(escape, 0.5f) + 0.15f;
                    if (vent.BurstsWithin(exitTime + 0.3f))
                        return (Mathf.Abs(dx) < 0.01f ? -Facing : Mathf.Sign(dx)) * escape;
                    continue;
                }
                // About to walk in: only if it can get across before the next burst.
                if (Mathf.Abs(targetSpeed) < 0.01f || Mathf.Sign(targetSpeed) != -Mathf.Sign(dx)) continue;
                float gap = Mathf.Abs(dx) - reach;
                if (gap > FireLookAhead) continue;
                float crossTime = (gap + 2f * reach) / Mathf.Abs(targetSpeed) + 0.15f;
                if (vent.BurstsWithin(crossTime)) return 0f;
            }
            return targetSpeed;
        }

        // Body half-width plus a little room, and how close to a vent's edge it starts judging the crossing.
        private const float FireMargin = 0.45f;
        private const float FireLookAhead = 1.2f;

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

            // A trade: its own strike is out in the same instant, so it lands too (both get staggered).
            if (hitbox != null && hitbox.IsActive) hitbox.ForceCheck();

            LastKnockback = tuning.KnockbackImmune ? Vector2.zero : info.Knockback;
            DeathLaunch = KillLaunchFor(info);
            health.Damage(info.Damage);
            StunDuration = tuning.StaggerTime;
            if (health.IsDead) return HitResult.Hit; // OnDied switched to Dead

            // Armoured (just broke free of a stun-lock): it takes the damage but doesn't flinch, so it can strike back.
            if (Time.time < armorUntil) return HitResult.Hit;
            // Poise: enough staggers in a row and it breaks free instead of flinching again.
            staggersInRow = Time.time - lastStaggerTime <= tuning.PoiseWindow ? staggersInRow + 1 : 1;
            lastStaggerTime = Time.time;
            bool grounded = IsGrounded && info.Knockback.y < tuning.LaunchThreshold;
            if (staggersInRow > tuning.Poise && grounded)
            {
                staggersInRow = 0;
                armorUntil = Time.time + tuning.ArmorTime;
                NextAttackTime = Time.time; // strike back right away
                return HitResult.Hit;
            }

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
            OnOneWay = false;
            if (Body.linearVelocity.y > 0.1f) return;
            if (Physics.Raycast(Body.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, 0.2f, groundMask,
                    QueryTriggerInteraction.Ignore))
            {
                // A platform it is currently passing through (collision off) doesn't count as standing on it.
                if (hit.collider.gameObject.layer == oneWayLayer && ownCollider != null
                    && Physics.GetIgnoreCollision(ownCollider, hit.collider)) return;
                IsGrounded = true;
                OnOneWay = hit.collider.gameObject.layer == oneWayLayer;
            }
        }

        // ---------- One-way platforms and jumping ----------

        private int oneWayLayer = -1;
        // How far below a one-way platform's top the feet may be and still count as standing on it (see UpdateOneWayCollisions).
        private const float LandingSink = 0.3f;
        private int oneWayMask;
        private float dropThroughUntil;
        private readonly Collider[] nearbyPlatforms = new Collider[8];

        /// <summary>Standing on a one-way platform (so it can drop through it).</summary>
        public bool OnOneWay { get; private set; }
        public float NextJumpTime { get; set; }
        public bool TargetGrounded => targetPlayer != null && targetPlayer.IsGrounded;
        public float TargetY => target != null ? target.position.y : Body.position.y;

        /// <summary>
        /// Never leaves the level it stands on: no jumping up, no dropping through, no walking off a ledge (Stage 4's tier
        /// grunts, they came down after Kruft like normal grunts).
        /// </summary>
        public bool StaysOnLevel { get; set; }

        /// <summary>Fall through the one-way platform it stands on (the player is below).</summary>
        public void DropThrough()
        {
            if (!StaysOnLevel) dropThroughUntil = Time.time + 0.35f;
        }

        /// <summary>
        /// Solid from above only: a one-way platform near the body collides only while the feet are on or above its
        /// top and the body isn't rising or dropping through; otherwise this enemy passes through it.
        /// </summary>
        private void UpdateOneWayCollisions()
        {
            if (oneWayMask == 0) return;
            if (ownCollider == null) ownCollider = GetComponent<Collider>();
            Vector3 pos = Body.position;
            float reach = Mathf.Abs(Body.linearVelocity.y) * Time.fixedDeltaTime + 1.5f;
            var center = pos + Vector3.up * 1f;
            var halfExtents = new Vector3(1.5f, 1f + reach, 2f);
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, nearbyPlatforms, Quaternion.identity,
                oneWayMask, QueryTriggerInteraction.Ignore);
            bool dropping = Time.time < dropThroughUntil;
            bool rising = Body.linearVelocity.y > 0.1f;
            for (int i = 0; i < count; i++)
            {
                var platform = nearbyPlatforms[i];
                float top = platform.bounds.max.y;
                // Landing at speed sinks the feet ~0.15-0.25 m into the slab for a step before the contact pushes
                // them out; a 0.05 m margin then read that as "below it" and let them fall through (Gauntlet
                // enemies jumped onto platforms and dropped straight through). Anything walking
                // underneath is metres below the top, so a generous margin is safe.
                bool ignore = dropping || rising || pos.y < top - LandingSink;
                Physics.IgnoreCollision(ownCollider, platform, ignore);
            }
        }

        /// <summary>Ground (Ground or OneWay) under x, searching down from fromY; false over a gap.</summary>
        public bool GroundBelow(float x, float fromY, float depth, out float y)
        {
            if (Physics.Raycast(new Vector3(x, fromY, Body.position.z), Vector3.down, out RaycastHit hit, depth, groundMask,
                    QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
            return false;
        }

        /// <summary>
        /// Jump to land just short of the player (on the surface he stands on), if the tuning allows it and the arc
        /// is within its height, range and speed. Returns true when it took off (now in the Jump state).
        /// </summary>
        public bool TryJumpToTarget()
        {
            if (!tuning.CanJump || StaysOnLevel || target == null || !IsGrounded || Time.time < NextJumpTime) return false;
            Vector3 from = Body.position;
            float dx = TargetX - from.x;
            float dy = TargetY - from.y;
            if (dy > tuning.JumpHeight || Mathf.Abs(dx) > tuning.JumpRange) return false;

            // Land about a metre short of him, on whatever surface is there (fall back to his own feet).
            float side = Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : Facing;
            float landX = TargetX - side * 1f;
            float landY = TargetY;
            if (GroundBelow(landX, TargetY + 1.5f, 3f, out float gy)) landY = gy;
            else landX = TargetX;

            return JumpTo(new Vector3(landX, landY, from.z));
        }

        /// <summary>
        /// The player is too high or too far to jump to in one go (grunts stood
        /// staring at him on a platform they could reach in two hops): jump onto the surface within reach that gets it
        /// highest towards him (a lower platform, a ledge), from where it tries again. True when it took off.
        /// </summary>
        public bool TryClimbToward()
        {
            if (!tuning.CanJump || StaysOnLevel || target == null || !IsGrounded || Time.time < NextJumpTime) return false;
            Vector3 from = Body.position;
            float dir = Mathf.Abs(TargetX - from.x) > 0.3f ? Mathf.Sign(TargetX - from.x) : Facing;
            var center = new Vector3(from.x + dir * tuning.JumpRange * 0.5f, from.y + tuning.JumpHeight * 0.5f + 0.5f, from.z);
            var half = new Vector3(tuning.JumpRange * 0.5f + 0.5f, tuning.JumpHeight * 0.5f, 2f);
            int count = Physics.OverlapBoxNonAlloc(center, half, climbCandidates, Quaternion.identity, groundMask,
                QueryTriggerInteraction.Ignore);
            bool found = false;
            float bestTop = 0f, bestScore = float.MaxValue;
            var best = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var b = climbCandidates[i].bounds;
                float top = b.max.y;
                // A step up (not the floor it's on), within jump height, and not above the player.
                if (top < from.y + 0.8f || top > from.y + tuning.JumpHeight || top > TargetY + 0.5f) continue;
                if (b.size.x < 1.2f) continue; // walls / thin edges aren't footing
                float x = Mathf.Clamp(TargetX, b.min.x + 0.6f, b.max.x - 0.6f);
                if (Mathf.Abs(x - from.x) > tuning.JumpRange || Mathf.Abs(x - from.x) < 0.3f) continue;
                // Something solid right above the landing spot (another platform) blocks it.
                if (Physics.Raycast(new Vector3(x, top + 0.1f, from.z), Vector3.up, 1.7f, groundMask & ~oneWayMask,
                        QueryTriggerInteraction.Ignore)) continue;
                // Highest first (closest to his height), then the one nearest to him.
                float score = -top * 10f + Mathf.Abs(TargetX - x);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestTop = top;
                    best = new Vector3(x, top, from.z);
                    found = true;
                }
            }
            return found && bestTop > from.y + 0.8f && JumpTo(best);
        }

        private readonly Collider[] climbCandidates = new Collider[16];

        /// <summary>A ballistic jump landing at <paramref name="land"/> (its arc peaks JumpArc above the higher end).</summary>
        private bool JumpTo(Vector3 land)
        {
            Vector3 from = Body.position;
            float landX = land.x, landY = land.y;
            float g = Mathf.Max(1f, tuning.Gravity);
            float rise = Mathf.Max(landY - from.y, 0f) + tuning.JumpArc;
            float vy = Mathf.Sqrt(2f * g * rise);
            float fall = rise - (landY - from.y);
            float airTime = vy / g + Mathf.Sqrt(2f * Mathf.Max(fall, 0f) / g);
            float vx = (landX - from.x) / Mathf.Max(airTime, 0.1f);
            if (Mathf.Abs(vx) > 14f) return false;

            NextJumpTime = Time.time + tuning.JumpCooldown;
            ReleaseToken();
            JumpState.Prepare(new Vector3(vx, vy, 0f));
            Machine.ChangeState(JumpState);
            return true;
        }
    }
}
