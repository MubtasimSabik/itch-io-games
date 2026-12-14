using Managers;
using Mechanics;
using UnityEngine;

namespace Player
{
    public class PlayerAnimations : MonoBehaviour
    {
        [Header("Floating on Death")]
        public Transform floatTarget; // set to PuddleSpawner.CurrentContactPoint
        //public Transform heldItem;    // item to destroy on death

        private Animator _anim;
        private Rigidbody2D _rb;
        private Collider2D[] _colliders;
        private MonoBehaviour[] _controlScripts;

        private bool _isPouring;
        private float _pourTime;
        private float _pourTimer;

        private bool _isDead;
        private PuddleSpawner _puddleSpawner;
        private const float FloatOffset = 0.2f;
        private const float FloatSpeed = 1f;

        private void Awake()
        {
            _anim = GetComponent<Animator>();
            _rb = GetComponent<Rigidbody2D>();
            _colliders = GetComponentsInChildren<Collider2D>();
            _controlScripts = GetComponents<MonoBehaviour>();
        }

        private void Update()
        {
            HandlePourTimer();

            if (_isDead)
            {
                FloatWithWater();
            }
        }

        private void HandlePourTimer()
        {
            if (_isPouring)
            {
                _pourTimer += Time.deltaTime;
                if (_pourTimer >= _pourTime)
                    _isPouring = false;
            }
        }

        private void FloatWithWater()
        {
            // if (_puddleSpawner == null && floatTarget != null)
            //     _puddleSpawner = floatTarget.GetComponentInParent<PuddleSpawner>();

            _puddleSpawner = FindFirstObjectByType<PuddleSpawner>();
        
            // if (_puddleSpawner == null)
            //     Debug.LogWarning("Could not find PuddleSpawner in scene.");
        
            if (_puddleSpawner != null)
            {
                var currentContact = _puddleSpawner.CurrentContactPoint;
                if (currentContact != null)
                {
                    float targetY = currentContact.position.y + FloatOffset;
                    Vector3 pos = transform.position;

                    //Debug.Log($"Floating: currentY = {pos.y}, targetY = {targetY}");

                    pos.y = Mathf.MoveTowards(pos.y, targetY, FloatSpeed * Time.deltaTime);
                    transform.position = pos;
                }
            }
        }



        public void PlayMovement(Vector2 moveInput, bool isGrounded)
        {
            if (_isDead || _isPouring || !isGrounded) return;
            _anim.Play(moveInput.x != 0 ? "Walk" : "Idle");
        }

        public void PlayJump()
        {
            if (_isDead) return;
            _anim.Play("Jump");
        }

        public void PlayPour(float duration = 0.8f)
        {
            if (_isDead) return;

            _anim.Play("Pour");
            _isPouring = true;
            _pourTime = duration;
            _pourTimer = 0f;
        }
    
        public void EndPour()
        {
            _isPouring = false;
        }


        public void PlayDeath()
        {
            if (_isDead) return;
            _isDead = true;

            _anim.Play("Death");

            foreach (var col in _colliders)
                col.enabled = false;

            foreach (var script in _controlScripts)
            {
                if (script != this)
                    script.enabled = false;
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 0f;
                _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        
            var holdPoint = transform.Find("HoldPoint");
            if (holdPoint != null)
                holdPoint.gameObject.SetActive(false);
        
            // Setup for float follow
            if (floatTarget != null)
            {
                _puddleSpawner = floatTarget.GetComponentInParent<PuddleSpawner>();
            }
            FindAnyObjectByType<DeathManager>()?.RegisterDeath();

        }
    }
}
