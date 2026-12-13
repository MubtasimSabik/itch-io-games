using Shooters;
using UnityEngine;
using System.Collections;
using Managers;

namespace Enemy
{
    public class RangeEnemyBehavior : MonoBehaviour
    {
        private enum EnemyState { Idle, SlowWalk, Alert, Attack }
        private EnemyState _currentState = EnemyState.SlowWalk;

        [Header("Audio")]
        public AudioClip idleClip;
        public AudioClip alertClip;
        public AudioClip attackClip;
        public AudioClip walkClip;
       
        private AudioSource _enemyAudio;
        private AudioSource _enemyThrowAudio;
        private AudioSource _enemyAlertAudio;
        private AudioSource _enemyWalkAudio;

        private bool _playedWalkSound;
        private bool _playedIdleSound;
        private bool _playedAlertSound;
        private bool _playedAttackSound;
        
        [Header("Movement Speeds")]
        public float slowWalkSpeed = 3f;

        [Header("State Durations")]
        public float slowWalkDuration = 4f;
        public float idleDuration = 2f;
        public float alertDuration = 1f;

        [Header("Ranges")]
        public float attackRange = 50f;

        [Header("Bounds")]
        public Transform leftBound;
        public Transform rightBound;

        [Header("Layers and Transforms")]
        public Transform player;
        public LayerMask acceptedLayers;

        [Header("FOV")]
        public float fieldOfViewAngle = 90f;
        public float detectionRange = 20f;

        [Header("Projectile Settings")]
        public GameObject[] projectilePrefabs;
        public Transform firePoint;
        
        public bool isAggro;

        private EnemyDeath _enemyDeath;
        // [Header("Attack Settings")]
        // public float attackCooldown = 1.5f; // Time between attacks
        // private float _nextAttackTime;

        private bool _facingRight;
        private bool _fov;
        private float _stateTimer;
        private Rigidbody2D _rb;
        private Animator _animator;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int DeathState = Animator.StringToHash("Death");
        private static readonly int SlowWalkState = Animator.StringToHash("SlowWalk");
        private static readonly int AlertState = Animator.StringToHash("Alert");
        private static readonly int AttackState = Animator.StringToHash("Attack");

        void Start()
        {
            isAggro = true;
            _enemyDeath = GetComponent<EnemyDeath>();
            _enemyDeath.isDead = false;
            _rb = GetComponent<Rigidbody2D>();
            _animator = GetComponent<Animator>();
            _stateTimer = slowWalkDuration; // Start with walking
            
            _enemyAudio = transform.Find("Enemy_Audio").GetComponent<AudioSource>();
            _enemyAlertAudio = transform.Find("EnemyAlert_Audio").GetComponent<AudioSource>();
            _enemyWalkAudio = transform.Find("EnemyWalk_Audio").GetComponent<AudioSource>();
            _enemyThrowAudio = transform.Find("EnemyThrow_Audio").GetComponent<AudioSource>();
        }

        void Update()
        {
            if (_enemyDeath.isDead)
            {
                HandleDeathState();
            }

            else
            {
                if (isAggro && Time.frameCount % 5 == 0) // Check FOV every 5 frames
                { 
                    _fov = IsPlayerInFOV();
                }

                if (isAggro)
                {
                    switch (_currentState)
                    {
                        case EnemyState.Idle:
                            HandleIdleState();
                            break;
                        case EnemyState.SlowWalk:
                            HandleSlowWalkState();
                            break;
                        case EnemyState.Alert:
                            HandleAlertState();
                            break;
                        case EnemyState.Attack:
                            HandleAttackState();
                            break;
                    }
                }
                else if (!isAggro)
                {
                    HandleNeutralState();
                }
            }

        }
        
        public void SetAggro(bool state)
        {
            isAggro = state;
            //Debug.Log($"Enemy aggro set to: {_isAggro}");
        }

        public void HandleNeutralState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _animator.Play(IdleState);
            //_rb.gravityScale += 10;
        }

        private void HandleDeathState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _animator.Play(DeathState);
        }

        private void HandleIdleState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
            _animator.Play(IdleState);
            _playedAlertSound = false; 
            _playedAttackSound = false;

            if (!_playedIdleSound)
            {
                _enemyAudio.PlayOneShot(idleClip);
                _playedIdleSound = true;
            }
            
            if (_fov)
            {
                _currentState = EnemyState.Alert;
                _playedIdleSound = false;
                _stateTimer = alertDuration;
                return;
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0)
            {
                _playedIdleSound = false;
                _stateTimer = slowWalkDuration;
                _currentState = EnemyState.SlowWalk;
            }
        }

        private void HandleSlowWalkState()
        {
            _animator.Play(SlowWalkState);
            _playedAlertSound = false; 
            _playedAttackSound = false;
            
            if (!_playedWalkSound)
            {
                _enemyWalkAudio.clip = walkClip;
                _enemyWalkAudio.loop = true;
                _enemyWalkAudio.Play();
                _playedWalkSound = true;
            }

            float moveDirection = _facingRight ? 1f : -1f;
            _rb.linearVelocity = new Vector2(moveDirection * slowWalkSpeed, _rb.linearVelocity.y);

            // Flip sprite if bounds are reached
            if (_facingRight && transform.position.x >= rightBound.position.x)
            {
                FlipSprite();
            }
            else if (!_facingRight && transform.position.x <= leftBound.position.x)
            {
                FlipSprite();
            }

            if (_fov)
            {
                _enemyWalkAudio.Stop();
                _playedWalkSound = false;
                _currentState = EnemyState.Alert;
                _stateTimer = alertDuration;
                return;
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0)
            {
                _enemyWalkAudio.Stop();
                _playedWalkSound = false;
                _stateTimer = idleDuration;
                _currentState = EnemyState.Idle;
            }
        }

        private void HandleAlertState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop movement
            _animator.Play(AlertState);

            if (!_playedAlertSound)
            {
                _enemyAlertAudio.PlayOneShot(alertClip);
                _playedAlertSound = true;
            }
            
            _stateTimer -= Time.deltaTime;

            if (_stateTimer <= 0)
            {
                //Debug.Log("Switching from ALERT to ATTACK!"); // Debug check
                _playedAlertSound = false; 
                _currentState = EnemyState.Attack;
                _stateTimer = idleDuration; // Reset timer for next state change
            }
        }


        private void HandleAttackState()
        {
            _rb.linearVelocity = Vector2.zero; 
            _animator.Play(AttackState);

            // Fire projectile only if cooldown is over
            // if (Time.time >= _nextAttackTime)
            // {
            //     //FireProjectile();
            //     _nextAttackTime = Time.time + attackCooldown; // Set next fire time
            // }

            // Stay in attack state as long as player is in range
            if (!_fov || Vector2.Distance(player.position, transform.position) > attackRange)
            {
                    //Debug.Log("Player out of attack range, switching to SlowWalk.");
                    _currentState = EnemyState.SlowWalk;
                    _playedAttackSound = false;
                    _stateTimer = slowWalkDuration;
            }
        }
        
        private void FireProjectile()
        {
            if (projectilePrefabs.Length > 0 && firePoint != null)
            {
                // Randomly select a projectile from the array
                GameObject selectedProjectile = projectilePrefabs[Random.Range(0, projectilePrefabs.Length)];

                // Instantiate the chosen projectile
                GameObject projectile = Instantiate(selectedProjectile, firePoint.position, selectedProjectile.transform.rotation);
                EnemyProjectile projectileScript = projectile.GetComponent<EnemyProjectile>();

                if (!_playedAttackSound)
                {
                    _enemyThrowAudio.PlayOneShot(attackClip);
                    _playedAttackSound = true;
                }
                
                if (projectileScript != null)
                {
                    Vector2 direction = (player.position - firePoint.position).normalized;
                    projectileScript.SetDirection(direction);
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Barrier_Basic") || collision.collider.CompareTag("Barrier_Bouncy"))
            {
                FlipSprite();
            }
            
            if (collision.collider.CompareTag("DeathTag") || collision.collider.CompareTag("Projectile"))
            {
                _enemyDeath.isDead = true;
                StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
            }
            
        }

        private void FlipSprite()
        {
            _facingRight = !_facingRight;
            var transform1 = transform;
            Vector3 localScale = transform1.localScale;
            localScale.x *= -1;
            transform1.localScale = localScale;
        }
        
        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }

        private bool IsPlayerInFOV()
        {
            var transform1 = transform;
            Vector2 directionToPlayer = (player.position - transform1.position).normalized;
            float angleToPlayer = Vector2.Angle(transform1.right * (_facingRight ? 1 : -1), directionToPlayer);

            if (angleToPlayer < fieldOfViewAngle / 2)
            {
                var position = transform.position;
                RaycastHit2D hit = Physics2D.Raycast(position, directionToPlayer, detectionRange, acceptedLayers);
                Debug.DrawRay(position, directionToPlayer * detectionRange, Color.red, 0.1f);

                if (hit.collider != null)
                {
                    if (hit.collider.CompareTag("Player"))
                    {
                        return true;
                    }
                    if (hit.collider.CompareTag("Barrier_Basic") || hit.collider.CompareTag("Ground"))
                    {
                        return false;
                    }
                }
            }
            return false;
        }
    }
}
