using Player;
using UnityEngine;

namespace Environmental
{
    public class ElevatorPlayerHandler : MonoBehaviour
    {
        private Rigidbody2D _playerRb;
        private Transform _playerTransform;
        private PlayerJump _playerJump; 
        private Vector3 _lastPlatformPosition;
        private bool _isPlayerOnPlatform; //Track when the player is on the elevator

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerRb = other.GetComponent<Rigidbody2D>();
                _playerTransform = other.transform;
                _playerJump = other.GetComponent<PlayerJump>(); // Get reference to PlayerJump script
                _lastPlatformPosition = transform.position; // Store initial platform position
                _isPlayerOnPlatform = true; //Player is on the elevator
            }
        }

        private void FixedUpdate()
        {
            if (_isPlayerOnPlatform && _playerRb != null && _playerTransform != null)
            {
                // Calculate platform movement
                var position = transform.position;
                Vector3 platformMovement = position - _lastPlatformPosition;

                // Apply only Y-axis movement to the player, but keep their X movement free
                _playerTransform.position += new Vector3(0, platformMovement.y, 0);

                // Update last position for next frame
                _lastPlatformPosition = position;

                // Reset last position if the elevator stops moving
                if (platformMovement.magnitude < 0.01f)
                {
                    _lastPlatformPosition = transform.position;
                }
                
                if (Input.GetKeyDown(KeyCode.Space) && _playerJump.isGrounded)
                {
                    _playerTransform.SetParent(null); // Detach from platform
                    _playerRb.linearVelocity = new Vector2(_playerRb.linearVelocity.x, _playerJump.jumpSpeed); // Perform jump
                    _playerRb = null; // Reset reference so FixedUpdate() stops affecting the player
                    _isPlayerOnPlatform = false; //Player is no longer on the elevator
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerTransform.SetParent(null);
                _playerRb = null; // Reset reference
                _isPlayerOnPlatform = false; // Player leaves elevator
            }
        } 
    }
}

