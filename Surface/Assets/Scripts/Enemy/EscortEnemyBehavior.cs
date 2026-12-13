using UnityEngine;
using System.Collections;
using Managers;

namespace Enemy
{
    public class EscortEnemyBehavior : MonoBehaviour
    {
        private enum EnemyState { Idle, SlowWalk, Neutral }
        private EnemyState _currentState = EnemyState.SlowWalk;
        
        [Header("Audio")]
        public AudioClip alertClip;
        public AudioClip walkClip;
        //public AudioClip attackClip;
        //public AudioClip idleClip;
       
        private AudioSource _enemyAlertAudio;
        private AudioSource _enemyWalkAudio;
        //private AudioSource _enemyAudio;
        //private AudioSource _enemyAttackAudio;

        private bool _playedWalkSound;
        private bool _playedAlertSound;
        //private bool _playedIdleSound;
        //private bool _playedAttackSound;
        
        
        [Header("Movement Speeds")]
        public float slowWalkSpeed = 4f;
        
        [Header("State Durations")]
        public float slowWalkDuration = 4f;
        public float idleDuration = 0.9f;
        
        [Header("Bounds")]
        public Transform leftBound;
        public Transform rightBound;
        
        public bool isAggro = true;
        private float _stateTimer;
        private bool _facingRight = true;
        private EnemyDeath _enemyDeath;
        private Rigidbody2D _rb;
        private Animator _animator;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int DeathState = Animator.StringToHash("Death");
        private static readonly int AlertState = Animator.StringToHash("Alert");
        private static readonly int ChaseState = Animator.StringToHash("Chase");
        private int _aggroCollidersInside;

        void Start()
        {
            _enemyDeath = GetComponent<EnemyDeath>();
            _enemyDeath.isDead = false;
            _rb = GetComponent<Rigidbody2D>();
            _animator = GetComponent<Animator>();
            _stateTimer = slowWalkDuration;
            
            //_enemyAudio = transform.Find("Enemy_Audio").GetComponent<AudioSource>();
            _enemyAlertAudio = transform.Find("EnemyAlert_Audio").GetComponent<AudioSource>();
            _enemyWalkAudio = transform.Find("EnemyWalk_Audio").GetComponent<AudioSource>();
        }

        void Update()
        {
            if (_enemyDeath.isDead)
            {
                HandleDeathState();
            }
            //Debug.Log("current aggro state of this enemy" + isAggro);
            else
            {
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
                    }
                }
                else if (!isAggro)
                {
                    HandleNeutralState();
                }
            }
        }

        public void HandleNeutralState()
        {
            _rb.linearVelocity = Vector2.zero;
            _enemyWalkAudio.Stop();
            _animator.Play(IdleState);
        }
        
        private void HandleDeathState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); // Stop horizontal movement
            _enemyWalkAudio.Stop();
            _animator.Play(DeathState);
        }

        private void HandleIdleState()
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y); 
            _animator.Play(AlertState); //playing alert as idle

            if (!_playedAlertSound)
            {
                _enemyAlertAudio.PlayOneShot(alertClip);
                _enemyWalkAudio.Stop();
                _playedAlertSound = true;
            }
            
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0)
            {
                _stateTimer = slowWalkDuration;
                _playedAlertSound = false; 
                _currentState = EnemyState.SlowWalk;
            }
        }

        private void HandleSlowWalkState()
        {
            _animator.Play(ChaseState); // playing chase as slow walk
            _playedAlertSound = false; 
            
            float moveDirection = _facingRight ? 1f : -1f;
            _rb.linearVelocity = new Vector2(moveDirection * slowWalkSpeed, _rb.linearVelocity.y);

            if (!_playedWalkSound)
            {
                _enemyWalkAudio.clip = walkClip;
                _enemyWalkAudio.loop = true;
                _enemyWalkAudio.Play();
                _playedWalkSound = true;
            }
            
            if (_facingRight && transform.position.x >= rightBound.position.x)
            {
                FlipSprite();
            }
            else if (!_facingRight && transform.position.x <= leftBound.position.x)
            {
                FlipSprite();
            }
            
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0)
            {
                _stateTimer = idleDuration;
                _currentState = EnemyState.Idle;
            }
        }

        private void FlipSprite()
        {
            _facingRight = !_facingRight;
            var transform1 = transform;
            var localScale = transform1.localScale;
            localScale = new Vector3(-localScale.x, localScale.y, localScale.z);
            transform1.localScale = localScale;
        }
        
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Terminal")) 
            {
                _aggroCollidersInside++; // Increase count when entering a terminal trigger
                //Debug.Log($"Entered Terminal Aggro Collider. Count: {_aggroCollidersInside}");
                SetAggro(true);
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Terminal"))
            {
                _aggroCollidersInside--; // Decrease count when exiting a terminal trigger
                //Debug.Log($"Exited Terminal Aggro Collider. Count: {_aggroCollidersInside}");
        
                // Only go neutral if NO terminal colliders are still active
                if (_aggroCollidersInside == 0)
                {
                    SetAggro(false);
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            if (other.collider.CompareTag("Barrier_Basic"))
            {
                FlipSprite();
            }

            if (other.collider.CompareTag("DeathTag") || other.collider.CompareTag("Projectile"))
            {
                _enemyDeath.isDead = true;
                StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
            }
        }

        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }

        public void SetAggro(bool state)
        {
            isAggro = state;
            if (isAggro == false)
            {
                _currentState = EnemyState.Neutral;
            }
        }
    }
}