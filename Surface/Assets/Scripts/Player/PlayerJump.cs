using UnityEngine;
using Menu;

namespace Player
{
    public class PlayerJump : MonoBehaviour
    {
        private Rigidbody2D _playerBody;
        private GameControls _gameControls; 
        private bool _jumpPressed;
        
        public float jumpSpeed;
        public bool isGrounded;
        public bool isOnRamp;

        public LayerMask groundMask, basicBarrier, reflectBarrier;
        public LayerMask ramp;
        
        
        private float _startingGravity;

        // Gravity is stronger while rising and falling than when standing. PlayerBounce uses the rising value
        // so a sideways bounce slows down exactly like an upward one.
        public const float RisingGravityMultiplier = 1.5f;
        public const float FallingGravityMultiplier = 2f;

        [Header("Gizmos Offset")] 
        public float xOffset; 
        public float yOffset;
        [Header("Gizmos Size")] 
        public float xSize; 
        public float ySize;
        [Header("Ramp Gizmo Offset")] 
        public float rampXOffset; 
        public float rampYOffset;
        [Header("Ramp Gizmo Size")] 
        public float rampXSize; 
        public float rampYSize;

        void Awake()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _gameControls = new GameControls(); // Initialize input system

            _startingGravity = _playerBody.gravityScale;
            
            // Bind the Jump action from GameControls
            _gameControls.Player.Jump.performed += _ => _jumpPressed = true;
        }

        void OnEnable() => _gameControls.Enable(); 
        void OnDisable() => _gameControls.Disable();
        void OnDestroy() => _gameControls.Dispose();
     

        void Update()
        {
            // While hanging on a ledge, PlayerLedgeGrab owns the body (no gravity, no jumping).
            if (!PauseMenu.IsPaused && !PlayerVariables.IsGrabbing)
            {
                var position = transform.position;
                isGrounded = Physics2D.OverlapBox(new Vector2(position.x + xOffset, position.y + yOffset),
                    new Vector2(xSize, ySize), 0f, groundMask | basicBarrier | reflectBarrier);

                isOnRamp = Physics2D.OverlapBox(new Vector2(position.x + rampXOffset, position.y + rampYOffset),
                    new Vector2(rampXSize, rampYSize), 0f, ramp);

                if (isOnRamp)
                {
                    isGrounded = true;
                    _playerBody.gravityScale = _startingGravity * 0.2f; // Extra gravity on ramp
                }

                // Jump handling for keyboard and controller
                if (_jumpPressed && isGrounded)
                {
                    
                    _playerBody.linearVelocity = new Vector2(_playerBody.linearVelocity.x, jumpSpeed);
                    _jumpPressed = false; // Reset jump flag after jump
                }

                // Gravity adjustments
                if (_playerBody.linearVelocity.y > 0)
                {
                    _playerBody.gravityScale = _startingGravity * RisingGravityMultiplier;
                }
                else if (_playerBody.linearVelocity.y < 0)
                {
                    _playerBody.gravityScale = _startingGravity * FallingGravityMultiplier;
                }

                // Update player state
                PlayerVariables.IsJumping = !isGrounded;
                if (isGrounded)
                {
                    _playerBody.gravityScale = _startingGravity;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            var position = transform.position;
            Gizmos.DrawCube(new Vector2(position.x + xOffset, position.y + yOffset), new Vector2(xSize, ySize));

            Gizmos.color = Color.cyan;
            Gizmos.DrawCube(new Vector2(position.x + rampXOffset, position.y + rampYOffset), new Vector2(rampXSize, rampYSize));
        }
    }
}

