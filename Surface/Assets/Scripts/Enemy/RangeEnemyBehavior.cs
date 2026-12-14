using Shooters;
using UnityEngine;

namespace Enemy
{
    /// <summary>
    /// Ranged enemy. Patrols, and when it sees the player: alert, then throws at them from where it stands.
    ///
    /// Idle / SlowWalk -> sees player -> Alert (plays out in full) -> Attack -> one throw per attack cycle,
    /// always facing the player. It keeps throwing while the player is in range and was seen recently,
    /// then goes back to patrolling.
    /// </summary>
    public class RangeEnemyBehavior : EnemyController
    {
        private enum State { Idle, SlowWalk, Alert, Attack }

        [Header("Audio")]
        public AudioClip idleClip;
        public AudioClip attackClip;

        [Header("Ranges")]
        public float attackRange = 50f;

        [Header("Layers and Transforms")]
        public Transform player;
        public LayerMask acceptedLayers;

        [Header("FOV")]
        public float fieldOfViewAngle = 90f;
        public float detectionRange = 20f;

        [Header("Projectile Settings")]
        public GameObject[] projectilePrefabs;
        public Transform firePoint;

        [Header("Attack")]
        [Tooltip("How long the enemy keeps throwing after losing sight of the player (seconds).")]
        public float loseSightTime = 1.5f;

        private State _state;

        private AudioSource _idleAudio;
        private AudioSource _throwAudio;
        private AudioSource _alertAudio;
        private AudioSource _walkAudio;

        protected override bool StartsFacingRight => false;

        protected override void Start()
        {
            base.Start();
            isAggro = true;

            _idleAudio = FindAudio("Enemy_Audio");
            _alertAudio = FindAudio("EnemyAlert_Audio");
            _walkAudio = FindAudio("EnemyWalk_Audio");
            _throwAudio = FindAudio("EnemyThrow_Audio");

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
                    // Let the alert play out instead of cutting it off.
                    if (StateTimer <= 0f && AnimationFinished(AlertAnim)) Enter(State.Attack);
                    break;

                case State.Attack:
                    StopMoving();
                    if (!AnimationFinished(AttackAnim)) break;
                    var inRange = Vector2.Distance(player.position, transform.position) <= attackRange;
                    if (inRange && SawPlayerWithin(loseSightTime)) StartThrow();
                    else Enter(State.SlowWalk);
                    break;
            }
        }

        private void Enter(State state)
        {
            if (_state == State.SlowWalk) StopLoop(_walkAudio);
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
                case State.Attack:
                    StartThrow();
                    break;
            }
        }

        private void StartThrow()
        {
            Face(player.position.x);
            RestartAnimation(AttackAnim);
        }

        /// <summary>Animation event on the attack clip: the moment the projectile leaves the hand.</summary>
        private void FireProjectile()
        {
            if (_state != State.Attack || IsDead) return;
            if (projectilePrefabs.Length == 0 || firePoint == null) return;

            var prefab = projectilePrefabs[Random.Range(0, projectilePrefabs.Length)];
            var projectile = Instantiate(prefab, firePoint.position, prefab.transform.rotation);
            if (_throwAudio != null && attackClip != null) _throwAudio.PlayOneShot(attackClip);

            if (projectile.TryGetComponent(out EnemyProjectile projectileScript))
            {
                projectileScript.SetDirection((player.position - firePoint.position).normalized);
            }
        }

        protected override void OnCollisionEnter2D(Collision2D collision)
        {
            base.OnCollisionEnter2D(collision);
            var isBarrier = collision.collider.CompareTag("Barrier_Basic") || collision.collider.CompareTag("Barrier_Bouncy");
            if (isBarrier && (_state == State.SlowWalk || _state == State.Idle)) Flip();
        }

        protected override void StopLoops() => StopLoop(_walkAudio);

        protected override void OnResume() => Enter(State.SlowWalk);
    }
}
