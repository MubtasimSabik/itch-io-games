using UnityEngine;

namespace Enemy
{
    /// <summary>
    /// Applies pushes from bounce barriers, the same way PlayerBounce does: an upward launch is set once,
    /// a sideways push starts at the same speed and slows down at the rate gravity slows this body on the
    /// way up. It is re-applied every physics step because the enemy behaviours rewrite the velocity every frame.
    /// </summary>
    public class EnemyBounce : MonoBehaviour
    {
        private Rigidbody2D _enemyBody;
        private float _sidewaysDeceleration;

        private Vector2 _launch;
        private bool _launchPending;
        private float _sidewaysSpeed;

        private void Start()
        {
            _enemyBody = GetComponent<Rigidbody2D>();
            _sidewaysDeceleration = Mathf.Abs(Physics2D.gravity.y) * _enemyBody.gravityScale;
        }

        private void FixedUpdate()
        {
            if (_launchPending)
            {
                _enemyBody.linearVelocity = _launch;
                _launchPending = false;
            }
            else if (_sidewaysSpeed != 0f)
            {
                _enemyBody.linearVelocity = new Vector2(_sidewaysSpeed, _enemyBody.linearVelocity.y);
                _sidewaysSpeed = Mathf.MoveTowards(_sidewaysSpeed, 0f, _sidewaysDeceleration * Time.fixedDeltaTime);
            }
        }

        /// <summary>Returns false while a sideways push is still running, so staying in contact doesn't restart it.</summary>
        public bool ApplyBounceForce(Vector2 force, bool sideways = false)
        {
            if (sideways)
            {
                if (_sidewaysSpeed != 0f) return false;
                _sidewaysSpeed = force.x;
            }
            else
            {
                _launch = force;
                _launchPending = true;
            }

            return true;
        }
    }
}
