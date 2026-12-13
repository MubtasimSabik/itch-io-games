using UnityEngine;
using System.Collections;
using Managers;
using Player;

namespace Enemy
{
    public class EnemyBehavior : MonoBehaviour
    {
        private enum EnemyState { Idle, SlowWalk, Alert, Chase, Attack }
        private EnemyState _currentState = EnemyState.SlowWalk;
        private bool _hasAttacked;
        
        [Header("Audio")]
        public AudioClip idleClip;
        public AudioClip alertClip;
        public AudioClip attackClip;
        public AudioClip walkClip;
       
        private AudioSource _enemyAudio;
        private AudioSource _enemyAttackAudio;
        private AudioSource _enemyAlertAudio;
        private AudioSource _enemyWalkAudio;
        private AudioSource _enemyChaseAudio;

        private bool _playedWalkSound;
        private bool _playedIdleSound;
        private bool _playedAlertSound;
        private bool _playedAttackSound;
        private bool _playedChaseSound;
        
        
        [Header("Movement Speeds")]
        public float slowWalkSpeed = 4f;
        public float chaseSpeed = 20f;
        
        [Header("State Durations")]
        public float slowWalkDuration = 4f;
        public float idleDuration = 2f;
        public float alertDuration = 1f;
        
        [Header("Ranges")]
        public float chaseRange = 30f;
        public float attackRange = 7.5f;

        [Header("Bounds")]
        public Transform leftBound;
        public Transform rightBound;
        
        [Header("Layers and Transforms")]
        public Transform player;
        public LayerMask acceptedLayers;
        
        [Header("FOV")]
        public float fieldOfViewAngle = 90f;
        public float detectionRange = 30f;

        public bool isAggro;
        private float _stateTimer; 
        private bool _fov;
        private bool _facingRight = true;
       
        private EnemyDeath _enemyDeath;
        private Rigidbody2D _rb;
        private Animator _animator;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int DeathState = Animator.StringToHash("Death");
        private static readonly int SlowWalkState = Animator.StringToHash("SlowWalk");
        private static readonly int AlertState = Animator.StringToHash("Alert");
        private static readonly int ChaseState = Animator.StringToHash("Chase");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private Collider2D _handCollider;
        //private float startingGravity;
        void Start()
        {
            _enemyDeath = GetComponent<EnemyDeath>();
            _enemyDeath.isDead = false;
            _rb = GetComponent<Rigidbody2D>();
            _animator = GetComponent<Animator>();
            _stateTimer = slowWalkDuration; // Start with walking
            _handCollider = transform.Find("HandCollider").GetComponent<Collider2D>();
            
            _enemyAudio = transform.Find("Enemy_Audio").GetComponent<AudioSource>();
            _enemyAlertAudio = transform.Find("EnemyAlert_Audio").GetComponent<AudioSource>();
            _enemyWalkAudio = transform.Find("EnemyWalk_Audio").GetComponent<AudioSource>();
            _enemyChaseAudio = transform.Find("EnemyChase_Audio").GetComponent<AudioSource>();
            _enemyAttackAudio = transform.Find("EnemyAttack_Audio").GetComponent<AudioSource>();
            
            _handCollider.enabled = false;
            //startingGravity = _rb.gravityScale;
            isAggro = true;
        }

        void Update()
        {
            //Debug.Log("Current State: " + _currentState);
            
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
                        case EnemyState.Chase:
                            HandleChaseState();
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
            _enemyWalkAudio.Stop();
            //_rb.gravityScale += 10;
        }
        
        private void HandleDeathState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _enemyChaseAudio.Stop();
            _enemyWalkAudio.Stop();
            _animator.Play(DeathState);
        }

        private void HandleIdleState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _animator.Play(IdleState); // Play Idle animation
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
            _animator.Play(SlowWalkState); // Play SlowWalk animation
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
            else if (!_facingRight && (transform.position.x <= leftBound.position.x))
            {
                FlipSprite();
            }
            
        
            
            //Debug.Log("fov value: " + _fov);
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
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _animator.Play(AlertState); // Play Alert animation
            
            if (!_playedAlertSound)
            {
                _enemyAlertAudio.PlayOneShot(alertClip);
                _playedAlertSound = true;
            }

            //Debug.Log("In Alert State. before minus Timer: " + _stateTimer);
            _stateTimer -= Time.deltaTime;
            
            //Debug.Log("In Alert State. after minus Timer: " + _stateTimer);
            
            if (_stateTimer <= 0)
            {
                _playedAlertSound = false; 
                _currentState = EnemyState.Chase;
                //Debug.Log("Current State: " + _currentState);
            }
        }
        
        
        
        private void HandleChaseState()
        {
            _animator.Play(ChaseState); // Play Chase animation
            _playedAlertSound = false; 
            _playedAttackSound = false;
            
            if (!_playedChaseSound)
            {
                _enemyChaseAudio.clip = walkClip;
                _enemyChaseAudio.loop = true;
                _enemyChaseAudio.Play();
                _playedChaseSound = true;
            }

            var position = player.position;
            var position1 = transform.position;
            Vector2 directionToPlayer = (position - position1).normalized;
            _rb.linearVelocity = new Vector2(directionToPlayer.x * chaseSpeed, _rb.linearVelocity.y);
            var distance = Vector2.Distance(position, position1);
            
            // Adjust facing direction
            if ((directionToPlayer.x > 0 && !_facingRight) || (directionToPlayer.x < 0 && _facingRight))
            {
                FlipSprite();
            }

            if (distance <= attackRange)
            {
                _enemyChaseAudio.Stop();
                _playedChaseSound = false;
                _currentState = EnemyState.Attack;
                return;
            }
            // End chase if player is out of range
            if (distance > chaseRange) 
            {
                _animator.Play(AlertState);
                _enemyChaseAudio.Stop();
                _playedChaseSound = false;
                //Debug.Log("Player out of chase range");
                _currentState = EnemyState.Idle;
                _stateTimer = idleDuration;
                //FlipSprite();
            }
        }
        
        private void HandleAttackState()
        {
            _rb.linearVelocity = Vector2.zero; 
            _animator.Play(AttackState); // Play Attack animation
            
            // Add attack logic here 

            if (Vector2.Distance(player.position, transform.position) > attackRange)
            {
                _currentState = EnemyState.Idle;
                _playedAttackSound = false;
                _stateTimer = idleDuration;
            }
        }
        
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Barrier_Basic"))
            {
                FlipSprite();
            } 
            if (collision.collider.CompareTag("DeathTag") || collision.collider.CompareTag("Projectile"))
            {
                _enemyDeath.isDead = true;
                StartCoroutine(DelayedDeath(1.1f, "Enemy"));
            }
        }
        
        // private void ResumeMovement(bool moveRight)
        // {
        //     _currentState = EnemyState.SlowWalk; // Ensure SlowWalk state resumes
        //     
        //     if (_facingRight != moveRight) 
        //     {
        //         FlipSprite();
        //     }
        //     
        //     _facingRight = moveRight;
        //
        //     float direction = moveRight ? 1f : -1f;
        //     _rb.linearVelocity = new Vector2(direction * slowWalkSpeed, _rb.linearVelocity.y);
        // }
        
        public void EnableHandCollider()
        {
            if (!_playedAttackSound)
            {
                _enemyAttackAudio.PlayOneShot(attackClip);
                _playedAttackSound = true;
            }
            
            if (_handCollider != null)
            {
                _handCollider.enabled = true;
                _hasAttacked = false; // 
                
                //Debug.Log("HandCollider enabled.");
            }
        }

        // Detect collision with the player or deathtag
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player") && !_hasAttacked)
            {
                _hasAttacked = true;
                _handCollider.enabled = false;
                PlayerVariables.IsDead = true;
                StartCoroutine(DelayedDeath(1.5f, "Player")); 
            }

            if (collision.CompareTag("Barrier_Basic"))
            {
                FlipSprite();
            }
            
            if(collision.CompareTag("Projectile"))
            {
                StartCoroutine(DelayedDeath(1f, "Enemy")); 
            }
            
        }

        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }


        // private IEnumerator DelayedFlip(float delay)
        // {
        //     _animator.Play("Alert");
        //     yield return new WaitForSeconds(delay);
        //     _currentState = EnemyState.Idle;
        //     FlipSprite();
        // }

        private void FlipSprite()
        {
            _facingRight = !_facingRight;
            var transform1 = transform;
            var localScale = transform1.localScale;
            localScale = new Vector3(-localScale.x, localScale.y, localScale.z);
            transform1.localScale = localScale;
        }

        private bool IsPlayerInFOV()
        {
            var transform1 = transform;
            Vector2 directionToPlayer = (player.position - transform1.position).normalized;
            var angleToPlayer = Vector2.Angle(transform1.right * (_facingRight ? 1 : -1), directionToPlayer);
            
            if (!(angleToPlayer < fieldOfViewAngle / 2)) return false;
            
            var position = transform.position;
            var hit = Physics2D.Raycast(position, directionToPlayer, detectionRange, acceptedLayers);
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

            return false;
        }
    }
}

