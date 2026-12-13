using Player;
using UnityEngine;

namespace Environmental
{
    public class PlatformPlayerHandler : MonoBehaviour
    {
        private Rigidbody2D _playerRb;
        private Transform _playerTransform;
        // Upward speed that means the player jumped rather than being carried up.
        const float JumpDetachSpeed = 1f;
        private Vector3 _lastPlatformPosition;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerRb = other.GetComponent<Rigidbody2D>();
                _playerTransform = other.transform;
                _lastPlatformPosition = transform.position; // Store initial platform position

            }
        }

        private void FixedUpdate()
        {
            if (_playerRb != null && _playerTransform != null)
            {
                // Calculate platform movement
                var position = transform.position;
                Vector3 platformMovement = position - _lastPlatformPosition;

                // Apply only Y-axis movement to the player, but keep their X movement free
                _playerTransform.position += new Vector3(0, platformMovement.y, 0);

                // Update last position for next frame
                _lastPlatformPosition = position;

                // PlayerJump does the jumping; once the player is moving up on their own, stop carrying them.
                if (_playerRb.linearVelocity.y > JumpDetachSpeed)
                {
                    _playerTransform.SetParent(null);
                    _playerRb = null;
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                //Debug.Log("Player exited platform: Resetting movement.");
                _playerTransform.SetParent(null);
                _playerRb = null; // Reset reference
            }
        }
    }
}
