using Managers;
using Menu;
using UnityEngine;

namespace Player
{
    /// <summary>
    /// Ground check, jumping and gravity. Jumps are forgiving: a press shortly before landing is kept
    /// (jump buffer), a jump still works shortly after running off a ledge (coyote time), and letting go
    /// of jump while rising cuts the jump short. Tuning lives in PlayerMovementSettings.
    /// </summary>
    public class PlayerJump : MonoBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        public PlayerMovementSettings Settings => settings;

        public bool isGrounded;
        public bool isOnRamp;

        public LayerMask groundMask, basicBarrier, reflectBarrier;
        public LayerMask ramp;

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

        private Rigidbody2D _playerBody;
        private float _startingGravity;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressTime = float.NegativeInfinity;
        // True from a jump until it starts falling, so letting go only shortens real jumps (not bounces).
        private bool _jumpRising;

        void Awake()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _startingGravity = _playerBody.gravityScale;
        }

        void Update()
        {
            if (PauseMenu.IsPaused) return;

            var jump = GameInput.Player.Jump;
            if (jump.WasPressedThisFrame()) _lastJumpPressTime = Time.time;

            // While hanging on a ledge, PlayerLedgeGrab owns the body (no gravity, no jumping).
            if (PlayerVariables.IsGrabbing) return;

            UpdateGroundCheck();
            if (isGrounded) _lastGroundedTime = Time.time;

            var buffered = Time.time - _lastJumpPressTime <= settings.jumpBufferTime;
            var canJump = Time.time - _lastGroundedTime <= settings.coyoteTime;
            if (buffered && canJump && !PlayerVariables.IsDead)
            {
                _playerBody.linearVelocity = new Vector2(_playerBody.linearVelocity.x, settings.jumpSpeed);
                _lastJumpPressTime = float.NegativeInfinity;
                _lastGroundedTime = float.NegativeInfinity;
                _jumpRising = true;
            }

            var velocityY = _playerBody.linearVelocity.y;
            if (_jumpRising)
            {
                if (velocityY <= 0f)
                {
                    _jumpRising = false;
                }
                else if (!jump.IsPressed())
                {
                    _playerBody.linearVelocity = new Vector2(_playerBody.linearVelocity.x, velocityY * settings.jumpReleaseMultiplier);
                    _jumpRising = false;
                }
            }

            UpdateGravity();
            PlayerVariables.IsJumping = !isGrounded;
        }

        private void UpdateGroundCheck()
        {
            var position = transform.position;
            isGrounded = Physics2D.OverlapBox(new Vector2(position.x + xOffset, position.y + yOffset),
                new Vector2(xSize, ySize), 0f, groundMask | basicBarrier | reflectBarrier);
            isOnRamp = Physics2D.OverlapBox(new Vector2(position.x + rampXOffset, position.y + rampYOffset),
                new Vector2(rampXSize, rampYSize), 0f, ramp);
            if (isOnRamp) isGrounded = true;
        }

        // Stronger gravity on the way up and stronger still on the way down; normal gravity on the ground.
        private void UpdateGravity()
        {
            var velocityY = _playerBody.linearVelocity.y;
            if (isGrounded)
                _playerBody.gravityScale = _startingGravity;
            else if (velocityY > 0f)
                _playerBody.gravityScale = _startingGravity * settings.risingGravityMultiplier;
            else if (velocityY < 0f)
                _playerBody.gravityScale = _startingGravity * settings.fallingGravityMultiplier;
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
