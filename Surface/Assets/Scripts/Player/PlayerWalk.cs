using UnityEngine;
using Menu;
using Managers;
using System.Collections;
namespace Player
{
    public class PlayerWalk : MonoBehaviour
    {
        private Rigidbody2D _playerBody;
        private float _moveInputHorizontal;
        private PlayerJump _playerJump;
        private AudioSource _playerAudio;
        
        
        public float speed;
        //private float _startingGravity;
        

        // public AudioClip footstepClip;
        // private bool _isPlayingFootstep;

        private void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            PlayerVariables.CanMove = true; // Ensure movement starts enabled
            _playerJump = GetComponent<PlayerJump>();
            PlayerVariables.IsDead = false;
            //_startingGravity = _playerBody.gravityScale;
        }

        private void Update()
        {
            // Prevent movement if restricted
            if (!PlayerVariables.CanMove || PlayerVariables.IsGrabbing || PlayerVariables.IsDead)
            {
                _playerBody.linearVelocity = new Vector2(0, _playerBody.linearVelocity.y); // Stop horizontal movement
                PlayerVariables.IsWalking = false; // Reset walking state
                return;
            }

            // Handle horizontal movement input
            if (!PauseMenu.IsPaused)
            {
                _moveInputHorizontal = Input.GetAxis("Horizontal");
            }
            
            //_playerBody.linearVelocity = new Vector2(_moveInputHorizontal * speed, _playerBody.linearVelocity.y);

            if (_playerJump.isOnRamp)
            {
                // Adjust movement to align with the ramp's slope
                Vector2 moveDirection = Vector2.right * _moveInputHorizontal;
                moveDirection.y = -Mathf.Abs(moveDirection.x) * 0.10f; // Adjust slope handling
                _playerBody.linearVelocity = moveDirection * speed;
            }
            else
            {
                // Normal movement
                _playerBody.linearVelocity = new Vector2(_moveInputHorizontal * speed, _playerBody.linearVelocity.y);
            }
            
            // Update walking state
            PlayerVariables.IsWalking = Mathf.Abs(_moveInputHorizontal) > 0.01f;

            // Flip sprite based on movement direction
            if (PlayerVariables.IsWalking)
            {
                FlipSprite();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.collider.CompareTag("Barrier_Bouncy") )
            {
                FlipSprite();
            }
            if (collision.collider.CompareTag("DeathTag"))
            {
                PlayerVariables.IsDead = true;
                //Debug.Log("IsDead is setting to true");
                StartCoroutine(DelayedDeath(1.1f, "Player")); 
            }

            if (collision.collider.CompareTag("Projectile"))
            {
                PlayerVariables.IsDead = true;
                //Debug.Log(PlayerVariables.IsDead);
                StartCoroutine(DelayedDeath(1.1f, "Player")); 
            }
            
        }
        
        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }

        private void FlipSprite()
        {
            var scale = transform.localScale;
            if (_moveInputHorizontal > 0)
            {
                scale.x = Mathf.Abs(scale.x);
                PlayerVariables.IsFacingRight = true;
            }
            else if (_moveInputHorizontal < 0)
            {
                scale.x = -Mathf.Abs(scale.x);
                PlayerVariables.IsFacingRight = false;
            }

            transform.localScale = scale;
        }
    }
}
