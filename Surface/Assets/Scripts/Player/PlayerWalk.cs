using UnityEngine;
using Menu;
using Managers;
using System.Collections;

namespace Player
{
    /// <summary>
    /// Running. Speed eases towards the input with separate ground and air acceleration (PlayerMovementSettings),
    /// so starts and stops are quick on the ground and jumps keep their momentum in the air.
    /// </summary>
    public class PlayerWalk : MonoBehaviour
    {
        // Ramps tilt the run slightly downwards so the player follows the slope instead of launching off it.
        const float RampSlope = 0.1f;

        private Rigidbody2D _playerBody;
        private PlayerJump _playerJump;
        private float _moveInput;

        public float MaxSpeed => _playerJump.Settings.maxSpeed;

        private void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _playerJump = GetComponent<PlayerJump>();
            PlayerVariables.CanMove = true;
            PlayerVariables.IsDead = false;
        }

        private void Update()
        {
            if (!PlayerVariables.CanMove || PlayerVariables.IsGrabbing || PlayerVariables.IsDead)
            {
                _playerBody.linearVelocity = new Vector2(0, _playerBody.linearVelocity.y);
                PlayerVariables.IsWalking = false;
                return;
            }

            // No input while paused, so the player doesn't keep running after unpausing.
            _moveInput = PauseMenu.IsPaused ? 0f : Mathf.Clamp(GameInput.MoveX, -1f, 1f);

            var settings = _playerJump.Settings;
            var grounded = _playerJump.isGrounded;
            var target = _moveInput * settings.maxSpeed;
            var hasInput = Mathf.Abs(_moveInput) > 0.01f;
            var rate = grounded
                ? (hasInput ? settings.groundAcceleration : settings.groundDeceleration)
                : (hasInput ? settings.airAcceleration : settings.airDeceleration);
            var velocityX = Mathf.MoveTowards(_playerBody.linearVelocity.x, target, rate * Time.deltaTime);

            _playerBody.linearVelocity = _playerJump.isOnRamp
                ? new Vector2(velocityX, -Mathf.Abs(velocityX) * RampSlope)
                : new Vector2(velocityX, _playerBody.linearVelocity.y);

            PlayerVariables.IsWalking = hasInput;
            if (hasInput) FlipSprite();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Barrier_Bouncy"))
            {
                FlipSprite();
            }
            if (collision.collider.CompareTag("DeathTag") || collision.collider.CompareTag("Projectile"))
            {
                PlayerVariables.IsDead = true;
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
            if (_moveInput > 0)
            {
                scale.x = Mathf.Abs(scale.x);
                PlayerVariables.IsFacingRight = true;
            }
            else if (_moveInput < 0)
            {
                scale.x = -Mathf.Abs(scale.x);
                PlayerVariables.IsFacingRight = false;
            }

            transform.localScale = scale;
        }
    }
}
