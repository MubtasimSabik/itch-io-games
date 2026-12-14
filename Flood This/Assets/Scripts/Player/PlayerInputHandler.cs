using Controllers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayer;
        [Tooltip("How long after walking off an edge a jump still counts.")]
        [SerializeField] private float coyoteTime = 0.15f;
        [Tooltip("How long a jump pressed just before landing is remembered.")]
        [SerializeField] private float jumpBuffer = 0.12f;

        public float moveSpeed = 4f;
        public float jumpForce = 6f;

        // Ignore the ground for a moment after a jump, so the take-off frame doesn't count as landed.
        private const float JumpGroundIgnore = 0.1f;

        private Rigidbody2D _rb;
        private PlayerAnimations _anim;
        private DropCollector _collector;
        private PlayerInput _input;
        private ContactFilter2D _groundFilter;

        private Vector3 _fullBody;
        private float _moveInput;

        private bool _isGrounded;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _groundIgnoreTimer;

        private bool _canPour;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _anim = GetComponent<PlayerAnimations>();
            _collector = GetComponentInChildren<DropCollector>();
            _fullBody = transform.localScale;

            // Only surfaces under the ant count: contact normals pointing mostly up (45 to 135 degrees).
            _groundFilter = new ContactFilter2D();
            _groundFilter.SetLayerMask(groundLayer);
            _groundFilter.SetNormalAngle(45f, 135f);
        }

        private void OnEnable()
        {
            _input = GetComponent<PlayerInput>();
            if (_input == null || _input.actions == null) return;

            _input.actions["Move"].performed += OnMove;
            _input.actions["Move"].canceled += OnMoveCancel;
            _input.actions["Jump"].performed += OnJump;
            _input.actions["Pour"].performed += OnPour;

            _input.ActivateInput();
        }

        private void OnDisable()
        {
            if (_input == null || _input.actions == null) return;

            _input.actions["Move"].performed -= OnMove;
            _input.actions["Move"].canceled -= OnMoveCancel;
            _input.actions["Jump"].performed -= OnJump;
            _input.actions["Pour"].performed -= OnPour;
        }

        private void Update()
        {
            UpdateGrounded();

            _rb.linearVelocity = new Vector2(_moveInput * moveSpeed, _rb.linearVelocity.y);

            if (_moveInput < 0)
                transform.localScale = new Vector3(_fullBody.x, _fullBody.y, _fullBody.z);
            else if (_moveInput > 0)
                transform.localScale = new Vector3(-_fullBody.x, _fullBody.y, _fullBody.z);

            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= Time.deltaTime;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
                Jump();

            if (!_isGrounded && _rb.linearVelocity.y < -0.1f)
                _anim.PlayJump();

            _anim.PlayMovement(new Vector2(_moveInput, 0f), _isGrounded);
        }

        private void UpdateGrounded()
        {
            if (_groundIgnoreTimer > 0f)
            {
                _groundIgnoreTimer -= Time.deltaTime;
                _isGrounded = false;
            }
            else
            {
                _isGrounded = _rb.IsTouching(_groundFilter);
            }

            if (_isGrounded)
                _coyoteTimer = coyoteTime;
            else if (_coyoteTimer > 0f)
                _coyoteTimer -= Time.deltaTime;
        }

        private void Jump()
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
            _anim.PlayJump();

            _isGrounded = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _groundIgnoreTimer = JumpGroundIgnore;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("PourZone"))
                _canPour = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("PourZone"))
                _canPour = false;
        }

        private void OnMove(InputAction.CallbackContext ctx) => _moveInput = ctx.ReadValue<float>();

        private void OnMoveCancel(InputAction.CallbackContext ctx) => _moveInput = 0f;

        private void OnJump(InputAction.CallbackContext ctx) => _jumpBufferTimer = jumpBuffer;

        private void OnPour(InputAction.CallbackContext ctx)
        {
            if (!_canPour) return;

            _collector.ResetDropCount();
            _anim.PlayPour();
        }
    }
}
