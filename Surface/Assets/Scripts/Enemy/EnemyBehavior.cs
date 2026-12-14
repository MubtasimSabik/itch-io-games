using Player;
using UnityEngine;

namespace Enemy
{
    /// <summary>
    /// Melee enemy. Patrols (walk, pause, walk), and when it sees the player: alert, chase, then attack.
    ///
    /// Idle / SlowWalk -> sees player -> Alert -> Chase -> in reach -> Attack -> one swing at a time.
    /// After a swing it swings again if the player is still in reach, otherwise goes straight back to chasing.
    /// It gives up the chase when it hasn't seen the player for a moment or they get too far away,
    /// and it never runs off a ledge.
    /// </summary>
    public class EnemyBehavior : EnemyController
    {
        private enum State { Idle, SlowWalk, Alert, Chase, Attack }

        [Header("Audio")]
        public AudioClip idleClip;
        public AudioClip attackClip;

        [Header("Movement Speeds")]
        public float chaseSpeed = 20f;

        [Header("Ranges")]
        public float chaseRange = 30f;
        public float attackRange = 7.5f;

        [Header("Layers and Transforms")]
        public Transform player;
        public LayerMask acceptedLayers;

        [Header("FOV")]
        public float fieldOfViewAngle = 90f;
        public float detectionRange = 30f;

        [Header("Chase")]
        [Tooltip("How long the enemy keeps chasing after losing sight of the player (seconds).")]
        public float loseSightTime = 1.5f;
        [Tooltip("What counts as floor when checking for ledges ahead while chasing.")]
        public LayerMask groundLayers;

        private State _state;
        private Collider2D _handCollider;
        private bool _hitThisSwing;

        private AudioSource _idleAudio;
        private AudioSource _attackAudio;
        private AudioSource _alertAudio;
        private AudioSource _walkAudio;
        private AudioSource _chaseAudio;

        protected override bool StartsFacingRight => true;

        protected override void Start()
        {
            base.Start();
            isAggro = true;
            if (groundLayers.value == 0) groundLayers = LayerMask.GetMask("Ground", "Barrier_Basic");

            _handCollider = transform.Find("HandCollider").GetComponent<Collider2D>();
            _handCollider.enabled = false;

            _idleAudio = FindAudio("Enemy_Audio");
            _alertAudio = FindAudio("EnemyAlert_Audio");
            _walkAudio = FindAudio("EnemyWalk_Audio");
            _chaseAudio = FindAudio("EnemyChase_Audio");
            _attackAudio = FindAudio("EnemyAttack_Audio");

            Enter(State.SlowWalk);
        }

        protected override void Tick()
        {
            UpdateSight(player, fieldOfViewAngle, detectionRange, acceptedLayers);
            StateTimer -= Time.deltaTime;

            switch (_state)
            {
                case State.Idle:
                    StopMoving();
                    if (CanSeePlayer) Enter(State.Alert);
                    else if (StateTimer <= 0f) Enter(State.SlowWalk);
                    break;

                case State.SlowWalk:
                    Patrol(slowWalkSpeed);
                    if (CanSeePlayer) Enter(State.Alert);
                    else if (StateTimer <= 0f) Enter(State.Idle);
                    break;

                case State.Alert:
                    StopMoving();
                    Face(player.position.x);
                    if (StateTimer <= 0f) Enter(State.Chase);
                    break;

                case State.Chase:
                    UpdateChase();
                    break;

                case State.Attack:
                    UpdateAttack();
                    break;
            }
        }

        private void Enter(State state)
        {
            ExitCurrent();
            _state = state;

            switch (state)
            {
                case State.Idle:
                    StateTimer = idleDuration;
                    PlayAnimation(IdleAnim);
                    if (_idleAudio != null && idleClip != null) _idleAudio.PlayOneShot(idleClip);
                    break;
                case State.SlowWalk:
                    StateTimer = slowWalkDuration;
                    PlayAnimation(SlowWalkAnim);
                    StartLoop(_walkAudio, walkClip);
                    break;
                case State.Alert:
                    StateTimer = alertDuration;
                    PlayAnimation(AlertAnim);
                    if (_alertAudio != null && alertClip != null) _alertAudio.PlayOneShot(alertClip);
                    break;
                case State.Chase:
                    PlayAnimation(ChaseAnim);
                    StartLoop(_chaseAudio, walkClip);
                    break;
                case State.Attack:
                    StartSwing();
                    break;
            }
        }

        private void ExitCurrent()
        {
            switch (_state)
            {
                case State.SlowWalk: StopLoop(_walkAudio); break;
                case State.Chase: StopLoop(_chaseAudio); break;
                case State.Attack: _handCollider.enabled = false; break;
            }
        }

        private void UpdateChase()
        {
            var distance = Vector2.Distance(player.position, transform.position);
            if (distance <= attackRange)
            {
                Enter(State.Attack);
                return;
            }
            if (distance > chaseRange || !SawPlayerWithin(loseSightTime))
            {
                Enter(State.Idle);
                return;
            }

            Face(player.position.x);
            if (HasGroundAhead(groundLayers))
            {
                PlayAnimation(ChaseAnim);
                Move(chaseSpeed);
            }
            else
            {
                // At a ledge: wait at the edge instead of running off it.
                StopMoving();
                PlayAnimation(IdleAnim);
            }
        }

        private void StartSwing()
        {
            StopMoving();
            Face(player.position.x);
            _hitThisSwing = false;
            RestartAnimation(AttackAnim);
        }

        private void UpdateAttack()
        {
            StopMoving();
            if (!AnimationFinished(AttackAnim)) return;

            // One swing done: the hitbox only stays live during the swing that opened it.
            _handCollider.enabled = false;
            var distance = Vector2.Distance(player.position, transform.position);
            if (distance <= attackRange) StartSwing();
            else if (SawPlayerWithin(loseSightTime)) Enter(State.Chase);
            else Enter(State.Idle);
        }

        /// <summary>Animation event on the attack clip: the moment the swing can hit.</summary>
        public void EnableHandCollider()
        {
            if (_state != State.Attack || IsDead) return;
            if (_attackAudio != null && attackClip != null) _attackAudio.PlayOneShot(attackClip);
            _handCollider.enabled = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") && !_hitThisSwing && _handCollider.enabled && _handCollider.IsTouching(other))
            {
                _hitThisSwing = true;
                _handCollider.enabled = false;
                PlayerVariables.IsDead = true;
                ReportDeath("Player", 1.5f);
            }

            if (other.CompareTag("Projectile")) Die();
        }

        protected override void OnCollisionEnter2D(Collision2D collision)
        {
            base.OnCollisionEnter2D(collision);
            // Turn around at a basic barrier while patrolling; while hunting the player it holds its ground.
            if (collision.collider.CompareTag("Barrier_Basic") && (_state == State.SlowWalk || _state == State.Idle)) Flip();
        }

        protected override void StopLoops()
        {
            StopLoop(_walkAudio);
            StopLoop(_chaseAudio);
        }

        protected override void OnResume() => Enter(State.SlowWalk);

        protected override void OnDeath() => _handCollider.enabled = false;
    }
}
