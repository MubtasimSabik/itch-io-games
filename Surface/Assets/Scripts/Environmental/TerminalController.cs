using Enemy;
using Player;
using UnityEngine;

namespace Environmental
{
    public class TerminalController : MonoBehaviour
    {
        [Header("Terminal Components")]
        public GameObject terminalOff;   // Reference to the "off" terminal state
        public GameObject terminalOn;    // Reference to the "on" terminal state
        public GameObject ePrompt;       // Reference to the "E" prompt UI element
        public GameObject showSpinner;
        public bool disableEPrompt;

        public bool isOn = true;       // Starts in the "active" (red) state
        
        [Header("Terminal Settings")]
        public float holdDuration = 2f;  // Time required to hold E to toggle the terminal
        //public float gizmosRadius = 30f;
        //public bool IsActive => _isOn;   // Public property to expose terminal state

        private EnemyBehavior _enemy;
        private RangeEnemyBehavior _rangeEnemy;
        private EscortEnemyBehavior _escortEnemy;
        private CapsuleCollider2D _aggroCollider;
        private BoxCollider2D _promptCollider; 
        private float _holdTimer;   // Tracks how long E has been held
        private bool _isNearTerminal; // Tracks if the player is near the terminal
        private bool _hasBeenInteracted; // Tracks if the terminal has already been used
        
        public AudioClip terminalAudioClip;
        private AudioSource _terminalAudio;

        
        void Start()
        {
            InitializeTerminal();
            _terminalAudio = transform.Find("Terminal_Audio").GetComponent<AudioSource>();


            _aggroCollider = GetComponent<CapsuleCollider2D>();
            _promptCollider = GetComponent<BoxCollider2D>();

            if (_aggroCollider == null)
            {
                //Debug.LogError($"TerminalController: _aggroCollider is MISSING on {gameObject.name}! Check this scene's Terminal.");
            }
        }

        void Update()
        {
            if (_hasBeenInteracted) return; 
            HandleTerminalInteraction();
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (_hasBeenInteracted) return;
    
            if (collision.CompareTag("Player"))
            {
                if (collision.IsTouching(_promptCollider))
                {
                    _isNearTerminal = true;
                    ShowEPrompt(true);
                }
            }

            if (collision.CompareTag("Enemy"))
            {
                _enemy = collision.GetComponent<EnemyBehavior>();
                _rangeEnemy = collision.GetComponent<RangeEnemyBehavior>();
                _escortEnemy = collision.GetComponent<EscortEnemyBehavior>();

                if (collision.IsTouching(_aggroCollider))
                {
                    if (_enemy != null) //  Only call if the enemy is actually this type
                    {
                        _enemy.SetAggro(true);
                    }

                    if (_rangeEnemy != null) // Only call if the enemy is this type
                    {
                        _rangeEnemy.SetAggro(true);
                    }

                    if (_escortEnemy != null)
                    {
                        _escortEnemy.SetAggro(true);
                    }
                }
            }
        }


        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                _isNearTerminal = false;
                ShowEPrompt(false);
                ResetHoldTimer();
            }

            if (collision.CompareTag("Enemy"))
            {
                _enemy = collision.GetComponent<EnemyBehavior>();
                _rangeEnemy = collision.GetComponent<RangeEnemyBehavior>();
                _escortEnemy = collision.GetComponent<EscortEnemyBehavior>();

                if (_enemy != null) //  Only handle melee enemies if they exist
                {
                    _enemy.SetAggro(false);
                    _enemy.HandleNeutralState();
                }

                if (_rangeEnemy != null) //  Only handle ranged enemies if they exist
                {
                    _rangeEnemy.SetAggro(false);
                    _rangeEnemy.HandleNeutralState();
                }
                // if (_escortEnemy != null) // Only handle escort enemies if they exist
                // {
                //     _escortEnemy.SetAggro(false);
                //     _escortEnemy.HandleNeutralState();
                // }
            }
        }

        
        private void InitializeTerminal()
        {
            // Set initial state to active (red gizmo)
            SetTerminalState(isOn);

            // Hide the "E" prompt at the start
            if (ePrompt != null) ePrompt.SetActive(false);
        }

        private void HandleTerminalInteraction()
        {
            if (!_isNearTerminal) return;

            if (Input.GetKey(KeyCode.E))
            {
                ShowSpinner(true);
                _holdTimer += Time.deltaTime;

                if (_holdTimer >= holdDuration)
                {
                    _hasBeenInteracted = true; // Mark as interacted
                    PlayerVariables.IsBarrierPlanning = true;
                    _terminalAudio.PlayOneShot(terminalAudioClip);
                    ToggleTerminal();
                    ResetHoldTimer();
                    ShowSpinner(false);
                    ShowEPrompt(false); 
                    _aggroCollider.enabled = false;
                }
            }
            else
            {
                ResetHoldTimer();
                ShowSpinner(false);
            }
        }

        private void ToggleTerminal()
        {
            isOn = !isOn;
            SetTerminalState(isOn);
            //Debug.Log($"Terminal toggled to {(_isOn ? "Active (Red)" : "Inactive (Green)")}");
        }

        private void SetTerminalState(bool isOn)
        {
            if (terminalOff) terminalOff.SetActive(!isOn);
            if (terminalOn) terminalOn.SetActive(isOn);
        }

        private void ShowEPrompt(bool show)
        {
            if (ePrompt == null || disableEPrompt) return; 
            ePrompt.SetActive(show);
        }
        private void ShowSpinner(bool show)
        {
            if (showSpinner != null) showSpinner.SetActive(show);
        }

        private void ResetHoldTimer()
        {
            _holdTimer = 0f;
        }
        
    }
}