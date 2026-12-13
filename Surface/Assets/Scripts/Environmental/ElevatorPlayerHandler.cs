using Player;
using UnityEngine;

namespace Environmental
{
    public class ElevatorPlayerHandler : MonoBehaviour
    {
        private Rigidbody2D _playerRb;
        private Transform _playerTransform;
        // Upward speed that means the player jumped rather than being carried up.
        const float JumpDetachSpeed = 1f;
        private Vector3 _lastPlatformPosition;
        private bool _isPlayerOnPlatform; //Track when the player is on the elevator

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerRb = other.GetComponent<Rigidbody2D>();
                _playerTransform = other.transform;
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
                
                // PlayerJump does the jumping; once the player is moving up on their own, stop carrying them.
                if (_playerRb.linearVelocity.y > JumpDetachSpeed)
                {
                    _playerTransform.SetParent(null);
                    _playerRb = null;
                    _isPlayerOnPlatform = false;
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

