using Player;
using UnityEngine;

namespace Environmental
{
    public class PlatformPlayerHandler : MonoBehaviour
    {
        private Rigidbody2D _playerRb;
        private Transform _playerTransform;
        private PlayerJump _playerJump; // Reference to PlayerJump script
        private Vector3 _lastPlatformPosition;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerRb = other.GetComponent<Rigidbody2D>();
                _playerTransform = other.transform;
                _playerJump = other.GetComponent<PlayerJump>(); // Get reference to PlayerJump script
                _lastPlatformPosition = transform.position; // Store initial platform position

                if (_playerRb != null)
                {
                    //Debug.Log("Player entered platform: Enabling vertical sync.");
                }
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

                // Check if Jump button (Space) is pressed and player is grounded
                if (Input.GetKeyDown(KeyCode.Space) && _playerJump.isGrounded)
                {
                    //Debug.Log("Player jumped: Detaching from platform.");
                    _playerTransform.SetParent(null); // Detach from platform
                    _playerRb.linearVelocity = new Vector2(_playerRb.linearVelocity.x, _playerJump.jumpSpeed); 
                    _playerRb = null; // Reset reference so Update() stops affecting the player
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
