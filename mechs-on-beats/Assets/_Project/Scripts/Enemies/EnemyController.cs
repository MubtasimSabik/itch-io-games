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
    public class EnemyController : MonoBehaviour, IHitReceiver, IDebugStateSource
    {
        [SerializeField] private EnemyTuning tuning;
        [SerializeField] private Transform visual;
        [SerializeField] private AnimationDriver animationDriver;
        [SerializeField] private Hitbox hitbox;
        [SerializeField] private Hurtbox hurtbox;
        [SerializeField] private TelegraphIndicator telegraph;
        [SerializeField] private LayerMask groundMask;

        private Health health;
        private Transform target;

        public EnemyTuning Tuning => tuning;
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

        public bool IsGrounded { get; private set; }
        public int Facing { get; private set; } = -1;
        /// <summary>Earliest Time.time this enemy may start another attack.</summary>
        public float NextAttackTime { get; set; }
        public Vector2 LastKnockback { get; private set; }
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

            health.SetMax(tuning.MaxHealth);
            health.Died += OnDied;

            Machine = new StateMachine<EnemyController>(this);
            Approach = new EnemyApproachState(this, Machine);
            TelegraphState = new EnemyTelegraphState(this, Machine);
            Attack = new EnemyAttackState(this, Machine);
            Stagger = new EnemyStaggerState(this, Machine);
            KnockedDown = new EnemyKnockedDownState(this, Machine);
            Dead = new EnemyDeadState(this, Machine);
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

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null) target = player.transform;
            Machine.ChangeState(Approach);
        }

        private void OnDisable()
        {
            ReleaseToken();
        }

        private void Update()
        {
            Machine.Tick(Time.deltaTime);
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
            Machine.ChangeState(Approach);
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

        public void ReceiveHit(in DamageInfo info)
        {
            health.Damage(info.Damage);
            LastKnockback = info.Knockback;
            if (health.IsDead) return; // OnDied switched to Dead

            // Face the attacker so stagger/launch read as a reaction to the hit.
            float dx = info.Attacker.position.x - Body.position.x;
            if (Mathf.Abs(dx) > 0.05f) Facing = dx > 0f ? 1 : -1;

            bool launch = info.Knockback.y >= tuning.LaunchThreshold || !IsGrounded;
            Machine.ChangeState(launch ? (IState)KnockedDown : Stagger);
        }

        private void OnDied()
        {
            Machine.ChangeState(Dead);
        }

        private void UpdateGround()
        {
            IsGrounded = false;
            if (Body.linearVelocity.y > 0.1f) return;
            IsGrounded = Physics.Raycast(Body.position + Vector3.up * 0.1f, Vector3.down, 0.2f, groundMask,
                QueryTriggerInteraction.Ignore);
        }
    }
}
