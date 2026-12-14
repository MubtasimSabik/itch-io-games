using System.Collections;
using Managers;
using UnityEngine;

namespace Enemy
{
    /// <summary>
    /// What every enemy shares: patrolling between two bounds, facing, looking for the player,
    /// looping audio, standing down when a terminal turns them off, and dying once.
    /// Each enemy type runs its own state machine in Tick().
    ///
    /// Animations are started only when a state begins (PlayAnimation), never every frame, so one-shot
    /// clips such as alerts and attacks play to the end and can be waited on (AnimationFinished).
    /// </summary>
    public abstract class EnemyController : MonoBehaviour
    {
        [Header("Audio")]
        public AudioClip alertClip;
        public AudioClip walkClip;

        [Header("Movement Speeds")]
        public float slowWalkSpeed = 4f;

        [Header("State Durations")]
        public float slowWalkDuration = 4f;
        public float idleDuration = 2f;
        public float alertDuration = 1f;

        [Header("Bounds")]
        public Transform leftBound;
        public Transform rightBound;

        public bool isAggro = true;

        protected static readonly int IdleAnim = Animator.StringToHash("Idle");
        protected static readonly int SlowWalkAnim = Animator.StringToHash("SlowWalk");
        protected static readonly int AlertAnim = Animator.StringToHash("Alert");
        protected static readonly int ChaseAnim = Animator.StringToHash("Chase");
        protected static readonly int AttackAnim = Animator.StringToHash("Attack");
        protected static readonly int DeathAnim = Animator.StringToHash("Death");

        // How often the line-of-sight check runs.
        const float SightCheckInterval = 0.1f;

        protected Rigidbody2D Body;
        protected Animator Anim;
        protected EnemyDeath DeathFlag;
        protected bool FacingRight;
        protected float StateTimer;
        protected bool IsDead { get; private set; }

        private int _currentAnimation;
        private bool _neutral;
        private bool _deathReported;
        private float _nextSightCheck;
        private bool _canSeePlayer;
        private float _lastSeenTime = float.NegativeInfinity;

        /// <summary>Which way the enemy faces at its starting scale (the sprite art differs per enemy).</summary>
        protected abstract bool StartsFacingRight { get; }

        /// <summary>Runs every frame while the enemy is alive and active.</summary>
        protected abstract void Tick();

        protected virtual void Start()
        {
            DeathFlag = GetComponent<EnemyDeath>();
            DeathFlag.isDead = false;
            Body = GetComponent<Rigidbody2D>();
            Anim = GetComponent<Animator>();
            FacingRight = StartsFacingRight;
        }

        protected virtual void Update()
        {
            // Lasers set the flag directly (and report the death themselves).
            if (DeathFlag.isDead && !IsDead) EnterDeath();
            if (IsDead)
            {
                StopMoving();
                return;
            }

            if (!isAggro)
            {
                if (!_neutral) HandleNeutralState();
                StopMoving();
                return;
            }

            if (_neutral)
            {
                _neutral = false;
                OnResume();
            }
            Tick();
        }

        public virtual void SetAggro(bool state)
        {
            isAggro = state;
        }

        /// <summary>Stands still and idles; called by terminals and when aggro is turned off.</summary>
        public void HandleNeutralState()
        {
            _neutral = true;
            StopMoving();
            StopLoops();
            PlayAnimation(IdleAnim);
        }

        /// <summary>Called when aggro comes back on after a neutral spell.</summary>
        protected virtual void OnResume() { }

        // ---------- movement and facing ----------

        protected void StopMoving() => Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);

        protected void Move(float speed) => Body.linearVelocity = new Vector2((FacingRight ? 1f : -1f) * speed, Body.linearVelocity.y);

        /// <summary>Walks in the facing direction and turns around at the patrol bounds.</summary>
        protected void Patrol(float speed)
        {
            if (FacingRight && rightBound != null && transform.position.x >= rightBound.position.x) Flip();
            else if (!FacingRight && leftBound != null && transform.position.x <= leftBound.position.x) Flip();
            Move(speed);
        }

        protected void Flip()
        {
            FacingRight = !FacingRight;
            var scale = transform.localScale;
            transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
        }

        protected void Face(float targetX)
        {
            var dx = targetX - transform.position.x;
            if ((dx > 0f && !FacingRight) || (dx < 0f && FacingRight)) Flip();
        }

        /// <summary>True when there is ground just ahead of the enemy's front foot.</summary>
        protected bool HasGroundAhead(LayerMask groundLayers)
        {
            var bounds = GetComponent<Collider2D>().bounds;
            var direction = FacingRight ? 1f : -1f;
            var probe = new Vector2(direction > 0 ? bounds.max.x + 0.3f : bounds.min.x - 0.3f, bounds.min.y + 0.2f);
            return Physics2D.Raycast(probe, Vector2.down, 1.5f, groundLayers).collider != null;
        }

        // ---------- sight ----------

        /// <summary>Checks line of sight to the player a few times a second and remembers when they were last seen.</summary>
        protected void UpdateSight(Transform player, float fieldOfView, float range, LayerMask layers)
        {
            if (Time.time < _nextSightCheck) return;
            _nextSightCheck = Time.time + SightCheckInterval;
            _canSeePlayer = CanSee(player, fieldOfView, range, layers);
            if (_canSeePlayer) _lastSeenTime = Time.time;
        }

        protected bool CanSeePlayer => _canSeePlayer;

        protected bool SawPlayerWithin(float seconds) => Time.time - _lastSeenTime <= seconds;

        private bool CanSee(Transform player, float fieldOfView, float range, LayerMask layers)
        {
            if (player == null) return false;
            Vector2 toPlayer = (player.position - transform.position).normalized;
            var forward = (Vector2)transform.right * (FacingRight ? 1f : -1f);
            if (Vector2.Angle(forward, toPlayer) >= fieldOfView / 2f) return false;

            var hit = Physics2D.Raycast(transform.position, toPlayer, range, layers);
            return hit.collider != null && hit.collider.CompareTag("Player");
        }

        // ---------- animation and audio ----------

        /// <summary>Starts an animation from its first frame, unless it is already the one playing.</summary>
        protected void PlayAnimation(int animation)
        {
            if (_currentAnimation == animation) return;
            RestartAnimation(animation);
        }

        protected void RestartAnimation(int animation)
        {
            Anim.Play(animation, 0, 0f);
            _currentAnimation = animation;
        }

        /// <summary>True once the given animation has played through to its end at least once.</summary>
        protected bool AnimationFinished(int animation)
        {
            var state = Anim.GetCurrentAnimatorStateInfo(0);
            return state.shortNameHash == animation && state.normalizedTime >= 1f;
        }

        protected AudioSource FindAudio(string childName)
        {
            var child = transform.Find(childName);
            return child != null ? child.GetComponent<AudioSource>() : null;
        }

        protected static void StartLoop(AudioSource source, AudioClip clip)
        {
            if (source == null || clip == null) return;
            if (source.isPlaying && source.clip == clip) return;
            source.clip = clip;
            source.loop = true;
            source.Play();
        }

        protected static void StopLoop(AudioSource source)
        {
            if (source != null) source.Stop();
        }

        /// <summary>Stops every looping sound this enemy owns.</summary>
        protected abstract void StopLoops();

        // ---------- death ----------

        /// <summary>Kills the enemy once and reports it to the DeathManager after a short delay.</summary>
        protected void Die()
        {
            if (IsDead) return;
            DeathFlag.isDead = true;
            EnterDeath();
            ReportDeath("Enemy", 1.1f);
        }

        /// <summary>Shows the game-over screen for the player or this enemy, once.</summary>
        protected void ReportDeath(string who, float delay)
        {
            if (_deathReported) return;
            _deathReported = true;
            StartCoroutine(ReportDeathAfter(who, delay));
        }

        private IEnumerator ReportDeathAfter(string who, float delay)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(who);
        }

        private void EnterDeath()
        {
            IsDead = true;
            StopMoving();
            StopLoops();
            OnDeath();
            PlayAnimation(DeathAnim);
        }

        /// <summary>Extra clean-up when the enemy dies (for example switching off an attack hitbox).</summary>
        protected virtual void OnDeath() { }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("DeathTag") || collision.collider.CompareTag("Projectile"))
            {
                Die();
            }
        }
    }
}
