using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Physics shell around the player FSM. Owns the Rigidbody, ground sensing and one-way platforms,
    /// and exposes movement helpers; the states decide when to use them and when to transition.
    /// Input is sampled in Update (via <see cref="PlayerInputReader"/>), physics runs in FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour, IDebugStateSource, IAttackEventReceiver, IHitReceiver, IParryable
    {
        [SerializeField] private MovementTuning tuning;
        [Tooltip("Child that holds the meshes. Rotated to face movement; never moved by physics code.")]
        [SerializeField] private Transform visual;
        [SerializeField] private AnimationDriver animationDriver;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask oneWayMask;

        [Header("Combat")]
        [SerializeField] private FeelTuning feel;
        [Tooltip("Ground combo steps in order.")]
        [SerializeField] private AttackData[] combo;
        [Tooltip("Standalone heavy attack on its own button. Will cost more stamina once that exists.")]
        [SerializeField] private AttackData kick;
        [Tooltip("The kick can stand in for this combo step (index, 1 = Attack2): Attack1 → Kick → Attack3.")]
        [SerializeField] private int kickComboStep = 1;
        [Header("Air attacks")]
        [SerializeField] private AttackData airPunch;
        [SerializeField] private AttackData airUppercut;
        [SerializeField] private AttackData airKick;
        [Tooltip("EXPERIMENTAL. Leave empty to disable the dive stomp.")]
        [SerializeField] private AttackData diveStomp;
        [SerializeField] private Hitbox hitbox;
        [SerializeField] private Hurtbox hurtbox;
        [SerializeField] private Health health;
        [Tooltip("Layers holding enemy hurtboxes, for free-flow targeting.")]
        [SerializeField] private LayerMask enemyMask;

        private const float InputThreshold = 0.1f;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private readonly Collider[] nearbyPlatforms = new Collider[8];
        private readonly Collider[] snapHits = new Collider[16];
        private readonly Vector2[] snapPositions = new Vector2[16];

        private CapsuleCollider capsule;
        private float dropThroughUntil = float.NegativeInfinity;
        private float invulnerableUntil = float.NegativeInfinity;
        private Vector3 spawnPosition;

        public MovementTuning Tuning => tuning;
        public FeelTuning Feel => feel;
        public AttackData[] Combo => combo;
        public AttackData Kick => kick;
        public int KickComboStep => kickComboStep;
        public Hitbox Hitbox => hitbox;
        public AttackData DiveStompData => diveStomp;
        public Health Health => health;
        public Vector2 LastKnockback { get; private set; }
        /// <summary>How long the current Hitstun lasts (a normal hit, or being parried).</summary>
        public float StunDuration { get; private set; }
        public PlayerInputReader Input { get; private set; }
        public Rigidbody Body { get; private set; }
        public AnimationDriver Animation => animationDriver;
        public StateMachine<PlayerController> Machine { get; private set; }

        public bool IsGrounded { get; private set; }
        public bool IsOnOneWayPlatform { get; private set; }
        /// <summary>The first air attack per airtime gets reduced gravity; refreshed on landing or bounce.</summary>
        public bool AirHangAvailable { get; set; } = true;
        /// <summary>+1 right, -1 left.</summary>
        public int Facing { get; private set; } = 1;
        public TimeWindow Coyote { get; } = new TimeWindow();

        public IdleState Idle { get; private set; }
        public RunState Run { get; private set; }
        public JumpState Jump { get; private set; }
        public FallState Fall { get; private set; }
        public WalkState Walk { get; private set; }
        public AttackState Attack { get; private set; }
        public AirAttackState AirAttack { get; private set; }
        public DiveStompState DiveStomp { get; private set; }
        public HitstunState Hitstun { get; private set; }
        public PlayerCutsceneState Cutscene { get; private set; }
        public bool InCutscene => Machine.CurrentState == Cutscene;
        public BlockState Block { get; private set; }
        public ParryState Parry { get; private set; }

        public string DebugStateName => Machine != null ? Machine.CurrentStateName : "-";
        public bool HasMoveInput => Mathf.Abs(Input.MoveX) > InputThreshold;

        private void Awake()
        {
            Input = GetComponent<PlayerInputReader>();
            Body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            if (hitbox != null) hitbox.HitLanded += OnStrikeLanded; // punches and kicks pay when they connect

            // Movement lives on the XY plane; gravity is ours so it can differ rising vs falling.
            Body.useGravity = false;
            Body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Machine = new StateMachine<PlayerController>(this);
            Idle = new IdleState(this, Machine);
            Run = new RunState(this, Machine);
            Jump = new JumpState(this, Machine);
            Fall = new FallState(this, Machine);
            Walk = new WalkState(this, Machine);
            Attack = new AttackState(this, Machine);
            AirAttack = new AirAttackState(this, Machine);
            DiveStomp = new DiveStompState(this, Machine);
            Hitstun = new HitstunState(this, Machine);
            Cutscene = new PlayerCutsceneState(this, Machine);
            Block = new BlockState(this, Machine);
            Parry = new ParryState(this, Machine);

            if (animationDriver != null) Machine.StateChanged += animationDriver.HandleStateChanged;
        }

        private void Start()
        {
            spawnPosition = Body.position;
            // A cutscene may already have taken over (the intro seats the player before the first frame).
            if (Machine.CurrentState == null) Machine.ChangeState(Idle);
        }

        private void Update()
        {
            if (GamePause.IsPaused) return;
            Input.RunTapWindow = tuning.DoubleTapWindow;
            if (hurtbox != null && hurtbox.Invulnerable && Time.time >= invulnerableUntil) hurtbox.Invulnerable = false;
            Machine.Tick(Time.deltaTime);
            UpdateStamina(Time.deltaTime);
            UpdateVisualFacing();
            // Hitstun: the recoil lean plus the enemies' spinning stun icon over his head (developer 2026-12-13:
            // like the enemy HUD, replacing the circling stars).
            if (stunStars == null) stunStars = FX.StunStars.Create(transform, 2.25f, visual, showStars: false);
            bool stunned = Machine.CurrentState == Hitstun;
            stunStars.Shown = stunned;
            UpdateStunIcon(stunned);
        }

        private FX.StunStars stunStars;
        private FX.TelegraphIndicator stunIcon;

        private void UpdateStunIcon(bool stunned)
        {
            if (feel == null || feel.StunnedIcon == null) return;
            if (stunIcon == null)
            {
                if (!stunned) return;
                stunIcon = FX.TelegraphIndicator.Create(transform, feel.PlayerStunHeight, feel.PlayerStunScale);
            }
            if (stunned) stunIcon.SetIcon(feel.StunnedIcon, feel.PlayerStunColor, spin: true);
            else stunIcon.Hide();
        }

        // ---------- Stamina (developer design 2026-12-02) ----------

        /// <summary>Punches, kicks and jumps cost it; it refills while he stands, walks or runs.</summary>
        public StaminaPool Stamina { get; private set; }
        /// <summary>Unscaled time an action was last refused for lack of stamina (the bar flashes red).</summary>
        public float StaminaRefusedAt { get; private set; } = -10f;
        private float lastSpendTime = -10f;

        /// <summary>Off in the tutorial (stamina starts in Stage 1): actions are free and the bar is hidden.</summary>
        public bool UsesStamina { get; set; } = true;

        private bool HasStamina(float cost) => !UsesStamina || Stamina == null || Stamina.Has(cost);
        /// <summary>Enough stamina to hold a guard (one blocked hit's worth).</summary>
        public bool CanGuard => HasStamina(feel.BlockStaminaCost);
        public float PunchCost => feel.PunchStaminaCost;
        public float KickCost => feel.KickStaminaCost;

        /// <summary>
        /// Punches and kicks pay only when they connect (developer 2026-12-02: a whiff is free); you still need
        /// enough to throw one. One charge per swing, however many it hits. Kicks: standalone, combo kick, flying
        /// kick, dive stomp; everything else the hitbox swings is a punch.
        /// </summary>
        private void OnStrikeLanded(DamageInfo info)
        {
            if (hitbox == null || hitbox.LastSwingHits != 1) return;
            bool isKick = info.Attack != null && (info.Attack == kick || info.Attack == airKick || info.Attack == diveStomp);
            SpendStamina(isKick ? feel.KickStaminaCost : feel.PunchStaminaCost);
        }

        /// <summary>Charges an action (the Wants checks already made sure there's enough).</summary>
        public void SpendStamina(float cost)
        {
            if (Stamina == null || !UsesStamina) return;
            Stamina.TrySpend(cost);
            lastSpendTime = Time.time;
        }

        private void UpdateStamina(float dt)
        {
            if (Stamina == null) Stamina = new StaminaPool(feel.MaxStamina);
            else if (!Mathf.Approximately(Stamina.Max, feel.MaxStamina)) Stamina.SetMax(feel.MaxStamina); // tuned in play

            if (!UsesStamina) return;
            // A press that found too little stamina: flash the bar (once per press, while the press is buffered).
            bool refused = (Input.AttackPressed.IsOpen(Time.time, feel.AttackBufferTime) && !Stamina.Has(feel.PunchStaminaCost))
                           || (Input.KickPressed.IsOpen(Time.time, feel.AttackBufferTime) && !Stamina.Has(feel.KickStaminaCost))
                           || (Input.JumpPressed.IsOpen(Time.time, tuning.JumpBufferTime) && !Stamina.Has(feel.JumpStaminaCost))
                           || (Input.GuardPressed.IsOpen(Time.time, feel.AttackBufferTime) && !Stamina.Has(feel.BlockStaminaCost));
            if (refused && Time.unscaledTime - StaminaRefusedAt > 0.4f) StaminaRefusedAt = Time.unscaledTime;

            var state = Machine.CurrentState;
            bool resting = state == Idle || state == Walk || state == Run;
            if (resting && Time.time - lastSpendTime >= feel.StaminaRegenDelay) Stamina.Regenerate(feel.StaminaRegen * dt);
        }

        private void FixedUpdate()
        {
            UpdateOneWayCollisions();
            UpdateGround();
            Machine.FixedTick(Time.fixedDeltaTime);
        }

        // ---------- Queries used by states ----------

        public bool WantsJump => Input.JumpPressed.IsOpen(Time.time, tuning.JumpBufferTime) && HasStamina(feel.JumpStaminaCost);
        public bool CanJump => IsGrounded || Coyote.IsOpen(Time.time, tuning.CoyoteTime);


        public bool WantsAttack => combo != null && combo.Length > 0
                                   && Input.AttackPressed.IsOpen(Time.time, feel.AttackBufferTime)
                                   && HasStamina(feel.PunchStaminaCost);

        public bool WantsKick => kick != null && Input.KickPressed.IsOpen(Time.time, feel.AttackBufferTime)
                                 && HasStamina(feel.KickStaminaCost);
        /// <summary>Guard (L): a fresh press (tap = parry window) or the button held (block).</summary>
        public bool WantsGuard => (Input.GuardPressed.IsOpen(Time.time, feel.AttackBufferTime) || Input.BlockHeld)
                                  && HasStamina(feel.BlockStaminaCost);

        private int comboGraceStep = -1;
        private float comboGraceUntil;

        /// <summary>A combo step just finished: until the grace time runs out, the next attack continues the combo.</summary>
        public void OpenComboGrace(int nextStep)
        {
            comboGraceStep = nextStep;
            comboGraceUntil = Time.time + feel.ComboGraceTime;
        }

        private int TakeComboGrace()
        {
            int step = comboGraceStep >= 0 && Time.time <= comboGraceUntil ? comboGraceStep : -1;
            comboGraceStep = -1;
            return step;
        }

        /// <summary>Starts the ground combo: from its first step, or the next one if still inside the grace time.</summary>
        public void StartCombo()
        {
            int grace = TakeComboGrace();
            Attack.PrepareCombo(grace > 0 ? grace : 0);
            Machine.ChangeState(Attack);
        }

        public void StartKick()
        {
            Input.KickPressed.Clear();
            int grace = TakeComboGrace();
            if (grace > 0 && grace == kickComboStep) Attack.PrepareComboKick(grace);
            else Attack.PrepareSingle(kick);
            Machine.ChangeState(Attack);
        }

        /// <summary>Air attack picked by the held direction: down = dive stomp, up = uppercut, else punch.</summary>
        public void StartAirAttack()
        {
            Input.AttackPressed.Clear();
            if (Input.DownHeld && diveStomp != null)
            {
                Machine.ChangeState(DiveStomp);
                return;
            }
            var attack = Input.UpHeld && airUppercut != null ? airUppercut : airPunch;
            if (attack == null) return;
            AirAttack.Prepare(attack);
            Machine.ChangeState(AirAttack);
        }

        /// <summary>Flying kick: forward only.</summary>
        public void StartAirKick()
        {
            Input.KickPressed.Clear();
            if (airKick == null) return;
            AirAttack.Prepare(airKick);
            Machine.ChangeState(AirAttack);
        }

        /// <summary>Launch upward off an enemy: refreshes the air-attack hang.</summary>
        public void Bounce(float upwardSpeed)
        {
            var v = Body.linearVelocity;
            v.y = upwardSpeed;
            Body.linearVelocity = v;
            AirHangAvailable = true;
            Coyote.Clear();
            IsGrounded = false;
        }

        // Dropping through isn't a jump: it costs nothing.
        public bool WantsDropThrough => IsOnOneWayPlatform && Input.DownHeld && Input.JumpPressed.IsOpen(Time.time, tuning.JumpBufferTime);

        public bool IsRunning => Input.Running;

        /// <summary>The grounded state matching current input: Idle, Walk, or Run (after a double-tap).</summary>
        public IState GroundedState => !HasMoveInput ? Idle : IsRunning ? (IState)Run : Walk;

        // ---------- Actions used by states ----------

        public void StartJump()
        {
            SpendStamina(feel.JumpStaminaCost);
            var v = Body.linearVelocity;
            v.y = tuning.JumpVelocity;
            Body.linearVelocity = v;
            Input.JumpPressed.Clear();
            // Clearing coyote here is what prevents a second "coyote" jump right after this one.
            Coyote.Clear();
            IsGrounded = false;
        }

        public void StartDropThrough()
        {
            Input.JumpPressed.Clear();
            dropThroughUntil = Time.time + tuning.DropThroughTime;
            Coyote.Clear();
            IsGrounded = false;
        }

        public void CutJump()
        {
            var v = Body.linearVelocity;
            if (v.y <= 0f) return;
            v.y *= tuning.JumpCutMultiplier;
            Body.linearVelocity = v;
        }


        public void SetFacing(int direction)
        {
            if (direction != 0) Facing = direction > 0 ? 1 : -1;
        }

        public void SetVelocity(Vector2 velocity) => Body.linearVelocity = new Vector3(velocity.x, velocity.y, 0f);

        public void ApplyHorizontal(float dt, bool airborne)
        {
            float input = Input.MoveX;
            if (Mathf.Abs(input) > InputThreshold) SetFacing(input > 0f ? 1 : -1);

            float target = input * (IsRunning ? tuning.MaxRunSpeed : tuning.WalkSpeed);
            bool accelerating = Mathf.Abs(target) > 0.01f;
            float rate = airborne
                ? (accelerating ? tuning.AirAcceleration : tuning.AirDeceleration)
                : (accelerating ? tuning.GroundAcceleration : tuning.GroundDeceleration);

            var v = Body.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, target, rate * dt);
            Body.linearVelocity = v;
        }

        public void ApplyGravity(float dt)
        {
            var v = Body.linearVelocity;
            float g = tuning.Gravity;
            if (v.y < 0f) g *= tuning.FallGravityMultiplier;
            v.y = Mathf.Max(v.y - g * dt, -tuning.MaxFallSpeed);
            Body.linearVelocity = v;
        }

        /// <summary>Nearest enemy on the <paramref name="direction"/> side within snap range (free-flow targeting).</summary>
        public bool TryFindSnapTarget(int direction, out Vector2 targetPosition)
        {
            targetPosition = default;
            Vector2 origin = Body.position;
            int count = Physics.OverlapSphereNonAlloc(Body.position, feel.SnapRange, snapHits, enemyMask,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++) snapPositions[i] = snapHits[i].transform.position;

            int index = TargetSelection.PickIndex(origin, direction, snapPositions, count, feel.SnapRange, feel.SnapMaxVertical);
            if (index < 0) return false;
            targetPosition = snapPositions[index];
            return true;
        }

        // ---------- Getting hit ----------

        public HitResult ReceiveHit(in DamageInfo info)
        {
            comboGraceStep = -1; // getting hit breaks the combo
            // One guard button (developer design 2026-12-02): the guard always starts in block pose; a hit in its
            // first ParryWindow is parried (if parrying is unlocked) and plays the parry swing as the deflect,
            // later hits are blocked while the button is held. The swing itself keeps deflecting.
            var current = Machine.CurrentState;
            var mode = GuardMode.None;
            float age = 0f;
            // Out of stamina, the guard gives way: a hit while blocking lands in full (a parry is free).
            bool guardBroken = current == Block && !HasStamina(feel.BlockStaminaCost);
            if (current == Block && !guardBroken)
            {
                age = Block.Age;
                mode = Input.ParryAllowed && age <= feel.ParryWindow ? GuardMode.Parry : GuardMode.Block;
            }
            else if (current == Parry)
            {
                // The swing deflects until its window closes; a mistimed tap is a commitment.
                mode = Time.time <= Parry.WindowEnd ? GuardMode.Parry : GuardMode.None;
            }
            float dx = info.Attacker.position.x - Body.position.x;
            var result = GuardRules.Resolve(mode, Facing, dx, age, feel.ParryWindow);
            if (result == HitResult.Parried)
            {
                // A parry pays back stamina (developer 2026-12-03).
                if (UsesStamina && Stamina != null) Stamina.Regenerate(feel.ParryStaminaGain);
                if (current != Parry)
                {
                    Parry.Prepare(Time.time + feel.ParryWindow); // the deflect swing covers a follow-up hit
                    Machine.ChangeState(Parry);
                }
                return result; // no damage; the attacker gets stunned
            }
            if (result == HitResult.Blocked)
            {
                // Guarding costs stamina per blocked hit (developer 2026-12-02); it can't go below empty.
                SpendStamina(feel.BlockStaminaCost);
                if (health != null) health.Damage(info.Damage * feel.BlockDamageMultiplier);
                // Slide back a little but keep guarding.
                SetVelocity(new Vector2(-Facing * feel.BlockPushback, Body.linearVelocity.y));
                if (health != null && health.IsDead) Die();
                return result;
            }

            // A trade: his strike is out in the same instant, so it lands too (both get staggered).
            if (hitbox != null && hitbox.IsActive) hitbox.ForceCheck();

            LastKnockback = info.Knockback;
            StunDuration = feel.PlayerHitstun;
            if (health != null) health.Damage(info.Damage);
            if (hurtbox != null) hurtbox.Invulnerable = true;
            invulnerableUntil = Time.time + feel.PlayerInvulnerability;

            if (health != null && health.IsDead)
            {
                Die();
                return HitResult.Hit;
            }
            Machine.ChangeState(Hitstun);
            return HitResult.Hit;
        }

        // ---------- Cutscenes ----------

        /// <summary>Locks out all control and plays <paramref name="pose"/> (an animator state, e.g. "Sit").</summary>
        public void EnterCutscene(string pose = "Idle")
        {
            comboGraceStep = -1;
            if (hurtbox != null) hurtbox.Invulnerable = true;
            if (InCutscene) { Cutscene.Play(pose, 0.2f); return; }
            Cutscene.SetInitialPose(pose);
            Machine.ChangeState(Cutscene);
        }

        public void PlayCutscenePose(string pose, float blend = 0.2f)
        {
            if (InCutscene) Cutscene.Play(pose, blend);
        }

        /// <summary>Cutscene only: walk to <paramref name="x"/> (Walk animation), then stand in Idle. Call again to retarget.</summary>
        public void CutsceneWalkTo(float x, float speed)
        {
            if (InCutscene) Cutscene.WalkTo(x, speed);
        }

        public bool CutsceneWalking => InCutscene && Cutscene.Walking;

        /// <summary>Cutscene only: a scripted jump (he falls with normal gravity until the cutscene ends).</summary>
        public void CutsceneLeap(Vector2 velocity)
        {
            if (InCutscene) Cutscene.Leap(velocity);
        }

        /// <summary>Cutscene only: throw himself backwards in a slide to <paramref name="x"/>, keeping his facing.</summary>
        public void CutsceneSlideTo(float x, float speed)
        {
            if (InCutscene) Cutscene.MoveTo(x, speed, "Slide", false, "SlideEnd");
        }

        /// <summary>Hands control back (input pressed during the cutscene is discarded).</summary>
        public void ExitCutscene()
        {
            if (!InCutscene) return;
            if (hurtbox != null) hurtbox.Invulnerable = false;
            Input.AttackPressed.Clear();
            Input.KickPressed.Clear();
            Input.JumpPressed.Clear();
            Input.GuardPressed.Clear();
            Machine.ChangeState(IsGrounded ? GroundedState : Fall);
        }

        /// <summary>Pushed away by an enemy (we were shoving it): no damage, no i-frames, brief loss of control.</summary>
        public void Shove(Vector2 velocity, float stun)
        {
            comboGraceStep = -1;
            LastKnockback = velocity;
            StunDuration = stun;
            Machine.ChangeState(Hitstun);
        }

        /// <summary>An enemy parried our attack: we're the one left open.</summary>
        public void OnParried(bool onBeat)
        {
            LastKnockback = new Vector2(-Facing * 2f, 0f);
            StunDuration = feel.ParryStun * (onBeat ? feel.OnBeatParryStunMultiplier : 1f);
            Machine.ChangeState(Hitstun);
        }

        /// <summary>
        /// True (sandbox/testing): dying refills health and puts him back at his start at once. A stage's
        /// StageDirector turns it off: he collapses (the "Dead" pose, controls locked, can't be hit) and the director
        /// plays his line and restarts the stage.
        /// </summary>
        public bool RespawnsInPlace { get; set; } = true;

        private void Die()
        {
            if (!RespawnsInPlace)
            {
                Body.linearVelocity = new Vector3(0f, Mathf.Min(Body.linearVelocity.y, 0f), 0f);
                EnterCutscene("Dead");
                GameEvents.RaisePlayerDied();
                return;
            }
            GameEvents.RaisePlayerDied();
            health.Refill();
            Body.position = spawnPosition;
            Body.linearVelocity = Vector3.zero;
            Machine.ChangeState(Idle);
        }

        // ---------- Animation events ----------

        public void OnHitboxOn()
        {
            if (Machine.CurrentState is AttackStateBase attack) attack.HandleHitboxOn();
        }

        public void OnHitboxOff()
        {
            if (Machine.CurrentState is AttackStateBase attack) attack.HandleHitboxOff();
        }

        public void OnComboWindowOpen()
        {
            if (Machine.CurrentState is AttackStateBase attack) attack.HandleComboWindowOpen();
        }

        // ---------- Sensing ----------

        private void UpdateGround()
        {
            IsGrounded = false;
            IsOnOneWayPlatform = false;

            // Rising means we just jumped or got launched; never count that as grounded or the
            // jump would be cancelled on its first physics step.
            if (Body.linearVelocity.y <= 0.1f)
            {
                float radius = capsule.radius * 0.9f;
                const float lift = 0.05f;
                Vector3 feet = Body.position;
                Vector3 origin = feet + Vector3.up * (radius + lift);
                int mask = groundMask | oneWayMask;
                int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, groundHits,
                    lift + tuning.GroundProbeDistance, mask, QueryTriggerInteraction.Ignore);

                bool dropping = Time.time < dropThroughUntil;
                for (int i = 0; i < count; i++)
                {
                    var hit = groundHits[i];
                    if (hit.normal.y < 0.6f) continue; // walls and steep faces

                    bool oneWay = (oneWayMask.value & (1 << hit.collider.gameObject.layer)) != 0;
                    if (oneWay)
                    {
                        if (dropping) continue;
                        if (hit.collider.bounds.max.y > feet.y + 0.1f) continue; // passing up through it
                        IsOnOneWayPlatform = true;
                    }
                    IsGrounded = true;
                }
            }

            // While grounded the coyote stamp keeps refreshing; after walking off a ledge it keeps the
            // last grounded time, which is what lets a slightly late jump still fire.
            if (IsGrounded)
            {
                Coyote.Mark(Time.time);
                AirHangAvailable = true;
            }
        }

        /// <summary>
        /// Turns collision off for any nearby one-way platform whose top is above our feet (or while
        /// dropping through), so we pass up through it and land on it from above.
        /// </summary>
        private void UpdateOneWayCollisions()
        {
            Vector3 pos = Body.position;
            float height = capsule.height;
            float reach = Mathf.Abs(Body.linearVelocity.y) * Time.fixedDeltaTime + 1f;
            var center = pos + Vector3.up * (height * 0.5f);
            var halfExtents = new Vector3(capsule.radius + 1f, height * 0.5f + reach, 2f);

            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, nearbyPlatforms, Quaternion.identity,
                oneWayMask, QueryTriggerInteraction.Ignore);

            bool dropping = Time.time < dropThroughUntil;
            bool rising = Body.linearVelocity.y > 0.1f;
            for (int i = 0; i < count; i++)
            {
                var platform = nearbyPlatforms[i];
                var bounds = platform.bounds;
                float top = bounds.max.y;

                // Ledge assist. Without it, a jump apex or air attack that ends with the feet a few cm below the
                // top leaves the player inside the platform, where collision is off, so they fall through.
                if (!dropping && !rising && pos.y < top && pos.y >= top - tuning.PlatformSnapUpHeight
                    && pos.x >= bounds.min.x && pos.x <= bounds.max.x)
                {
                    pos.y = top;
                    Body.position = pos;
                    var v = Body.linearVelocity;
                    if (v.y < 0f) v.y = 0f;
                    Body.linearVelocity = v;
                }

                bool ignore = dropping || pos.y < top - 0.05f;
                Physics.IgnoreCollision(capsule, platform, ignore);
            }
        }

        private void UpdateVisualFacing()
        {
            if (visual == null) return;
            // Models face +Z; turning ±90° makes them face along the play plane.
            visual.localRotation = Quaternion.Euler(0f, Facing > 0 ? 90f : -90f, 0f);
        }
    }
}
