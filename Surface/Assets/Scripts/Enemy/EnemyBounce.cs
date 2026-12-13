using UnityEngine;

namespace Enemy
{
    public class EnemyBounce : MonoBehaviour
    {
        private Rigidbody2D _enemyBody;
        private bool _isBeingPushed;
        private Vector2 _externalForce; // Store external force for application

        private void Start()
        {
            _enemyBody = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            if (_isBeingPushed)
            {
                // Apply the external force directly
                _enemyBody.linearVelocity = _externalForce;

                // Reset push state after force application
                ResetPushState();
            }
        }

        public void ApplyBounceForce(Vector2 force)
        {
            // Debug.Log($"Applying bounce force to enemy: {force}");
            _isBeingPushed = true;
            _externalForce = force;
        }

        private void ResetPushState()
        {
            // Debug.Log("Resetting enemy push state.");
            _isBeingPushed = false;
            _externalForce = Vector2.zero;
        }
    }
}