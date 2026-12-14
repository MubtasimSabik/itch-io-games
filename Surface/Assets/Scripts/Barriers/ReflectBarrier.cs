using Managers;
using UnityEngine;
using Player;

namespace Barriers
{
    public class ReflectBarrier : MonoBehaviour
    {
        private bool _playerNearby;
        private bool _isMovingBarrier;
        public float moveSpeed = 15f;

        private Transform _playerTransform;
        private Collider2D _playerCollider;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerNearby = true;
                _playerTransform = other.transform;
                _playerCollider = _playerTransform.GetComponent<Collider2D>();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _playerNearby = false;
                _isMovingBarrier = false;
                _playerTransform = null;
            }
        }

        void Update()
        {
            if (_playerNearby && GameInput.Player.Action.IsPressed())
            {
                _isMovingBarrier = true;
            }
            else
            {
                _isMovingBarrier = false;
            }

            if (_isMovingBarrier && _playerTransform != null)
            {
                MoveBarrier();
            }
        }

        private void MoveBarrier()
        {
            float horizontalInput = GameInput.MoveX; // A/D or Left/Right
            float verticalInput = GameInput.MoveY; // W/S or Up/Down

            if (horizontalInput != 0 || verticalInput != 0) 
            {
                Vector3 moveDirection = Vector3.zero;
                
                if (Mathf.Approximately(transform.parent.eulerAngles.z, 0f) || 
                    Mathf.Approximately(transform.parent.eulerAngles.z, 180f)) 
                {
                    
                    moveDirection = Vector3.right * (horizontalInput * moveSpeed * Time.deltaTime);
                }
                else if (Mathf.Approximately(transform.parent.eulerAngles.z, 270f) || 
                         Mathf.Approximately(transform.parent.eulerAngles.z, -90f))
                {
                    float playerHeight = _playerCollider.bounds.size.y;
                    var position = _playerTransform.position;
                    float minY = position.y - (playerHeight / 2f);
                    float maxY = position.y + (playerHeight / 2f);

                    var position1 = transform.parent.position;
                    float newY = position1.y + (verticalInput * moveSpeed * Time.deltaTime);

                    // movement within the player's height range
                    newY = Mathf.Clamp(newY, minY, maxY);

                    moveDirection = new Vector3(0, newY - position1.y, 0);
                }
                
                if (transform.parent != null)
                {
                    transform.parent.position += moveDirection;
                }

                // Prevent Player Flip While Holding E
                // if (_playerTransform != null)
                // {
                //     var localScale = _playerTransform.localScale;
                //     localScale = new Vector3(
                //         Mathf.Abs(localScale.x),
                //         localScale.y,
                //         localScale.z
                //     );
                //     _playerTransform.localScale = localScale;
                // }
            }
        }


    }
}
