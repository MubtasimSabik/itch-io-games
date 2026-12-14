using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float coyoteTime = 0.15f;

        public float moveSpeed = 4f;
        public float jumpForce = 6f;

        private Rigidbody2D _rb;
        private PlayerAnimations _anim;
        private DropCollector _collector;
        private PlayerInput _input;

        private Vector3 _fullBody;
        private Vector2 _moveInput;

        private bool _jumpPressed;
        private bool _isGrounded = true;
        private bool _actionPressed;
        private float _coyoteTimer;

        private bool _canPour;
        private bool _isPouring;
        private readonly float _pourDuration = 0.8f;
        private float _pourTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _anim = GetComponent<PlayerAnimations>();
            _collector = GetComponentInChildren<DropCollector>();
            _fullBody = transform.localScale;
        }

        private void OnEnable()
        {
            _input = GetComponent<PlayerInput>();

            if (_input != null && _input.actions != null)
            {
                _input.actions["Move"].performed += OnMove;
                _input.actions["Move"].canceled += OnMoveCancel;

                _input.actions["Jump"].performed += OnJump;
                _input.actions["Pour"].performed += OnPour;

                _input.ActivateInput();
            }
        }

        private void OnDisable()
        {
            if (_input.actions != null)
            {
                _input.actions["Move"].performed -= OnMove;
                _input.actions["Move"].canceled -= OnMoveCancel;

                _input.actions["Jump"].performed -= OnJump;
                _input.actions["Pour"].performed -= OnPour;
            }

            //_input?.DeactivateInput();
        }

        private void Update()
        {
            if (_isPouring)
            {
                _pourTimer += Time.deltaTime;
                if (_pourTimer >= _pourDuration)
                    _isPouring = false;

                return; // skip input while pouring
            }

            // Movement
            _rb.linearVelocity = new Vector2(_moveInput.x * moveSpeed, _rb.linearVelocity.y);

            if (_moveInput.x < 0)
                transform.localScale = new Vector3(_fullBody.x, _fullBody.y, _fullBody.z);
            else if (_moveInput.x > 0)
                transform.localScale = new Vector3(-_fullBody.x, _fullBody.y, _fullBody.z);

            // Jump
            if (_jumpPressed && _coyoteTimer > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                _anim.PlayJump();
                _jumpPressed = false;
                _isGrounded = false;
                _coyoteTimer = 0f;
            }

            if (!_isGrounded && _rb.linearVelocity.y < -0.1f)
            {
                _anim.PlayJump();
                _coyoteTimer -= Time.deltaTime;
            }

            _anim.PlayMovement(_moveInput, _isGrounded);

            // Pour Action
            if (_actionPressed)
            {
                _actionPressed = false;
                _isPouring = true;
                _pourTimer = 0f;
                _anim.PlayPour();
            }

            // if (_moveInput != Vector2.zero)
            //     Debug.Log($"{gameObject.name} moving with velocity: {_moveInput}");
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (((1 << collision.gameObject.layer) & groundLayer) != 0)
            {
                foreach (ContactPoint2D contact in collision.contacts)
                {
                    if (contact.normal.y > 0.5f)
                    {
                        _isGrounded = true;
                        _coyoteTimer = coyoteTime;
                        break;
                    }
                }
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (((1 << collision.gameObject.layer) & groundLayer) != 0)
                _isGrounded = false;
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

        // === Input Handlers ===

        private void OnMove(InputAction.CallbackContext ctx)
        {
            _moveInput = new Vector2(ctx.ReadValue<float>(), 0);
            //Debug.Log($"{gameObject.name} received Move input: {_moveInput.x}");
        }

        private void OnMoveCancel(InputAction.CallbackContext ctx)
        {
            _moveInput = Vector2.zero;
        }

        private void OnJump(InputAction.CallbackContext ctx)
        {
            if (_isGrounded)
                _jumpPressed = true;
        }

        private void OnPour(InputAction.CallbackContext ctx)
        {
            if (_canPour)
            {
                _collector.ResetDropCount();
                _anim.PlayPour();
            }
        }
    }
}