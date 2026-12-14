using UnityEngine;

namespace Assets.Scripts
{
    public class KittyMovement : MonoBehaviour
    {
        public float moveSpeed = 3f;
        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Animator _animator;
        private static readonly int IsMoving = Animator.StringToHash("isMoving");
        private SpriteRenderer _spriteRenderer;
        public bool canMove = true;

        public bool isMoving;
    
        void Start()
        {
            _rb = GetComponent<Rigidbody2D>();
            _animator = GetComponent<Animator>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (!canMove) return;
        
            _moveInput.x = Input.GetAxisRaw("Horizontal");
            _moveInput.y = Input.GetAxisRaw("Vertical");
            _moveInput = _moveInput.normalized; 
            isMoving = _moveInput.magnitude > 0;
            _animator.SetBool(IsMoving, _moveInput.magnitude > 0);
        
            FlipSprite();
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _moveInput * moveSpeed;
        }
    
        private void FlipSprite()
        {
            if (_moveInput.x != 0)
            {
                if (_moveInput.x != 0)
                    _spriteRenderer.flipX = _moveInput.x < 0;
            }
        }
    
        public void StopMovementImmediately()
        {
            _moveInput = Vector2.zero;
            _rb.linearVelocity = Vector2.zero; 
            _animator.SetBool(IsMoving, false);
        }

    }
}
