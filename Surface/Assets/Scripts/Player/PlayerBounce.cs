using UnityEngine;

namespace Player
{
    /// <summary>
    /// Applies pushes from bounce barriers.
    /// An upward launch sets the velocity once and gravity does the rest.
    /// A sideways push is measured against the upward bounce: at multipliers of 1 it starts at the same speed
    /// and slows down the way gravity slows the upward launch, covering the same distance. It is re-applied
    /// every physics step because PlayerWalk rewrites the horizontal velocity every frame and would cancel it otherwise.
    /// While the push is faster than walking it holds the player level, like a dash, so it can carry the player
    /// across a gap (Level 0's pit under ceiling spikes needs this); after that gravity takes over again.
    /// </summary>
    public class PlayerBounce : MonoBehaviour
    {
        [Tooltip("Sideways start speed compared with the upward bounce (1 = same speed).")]
        public float sidewaysSpeedMultiplier = 1.2f;
        [Tooltip("Sideways distance compared with the upward bounce height (1 = same distance).")]
        public float sidewaysDistanceMultiplier = 2.65f;

        private Rigidbody2D _playerBody;
        private PlayerWalk _walk;
        private float _sidewaysDeceleration;

        private Vector2 _launch;
        private bool _launchPending;
        private float _sidewaysSpeed;

        private void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _walk = GetComponent<PlayerWalk>();
            // Distance = speed^2 / (2 x deceleration), so scaling speed by s and distance by d scales deceleration by s^2 / d.
            var risingGravity = GetComponent<PlayerJump>().Settings.risingGravityMultiplier;
            var risingDeceleration = Mathf.Abs(Physics2D.gravity.y) * _playerBody.gravityScale * risingGravity;
            _sidewaysDeceleration = risingDeceleration * sidewaysSpeedMultiplier * sidewaysSpeedMultiplier / sidewaysDistanceMultiplier;
        }

        private void FixedUpdate()
        {
            if (_launchPending)
            {
                _playerBody.linearVelocity = _launch;
                _launchPending = false;
                PlayerVariables.IsBeingPushed = false;
            }
            else if (_sidewaysSpeed != 0f)
            {
                var holdLevel = Mathf.Abs(_sidewaysSpeed) > _walk.MaxSpeed;
                _playerBody.linearVelocity = new Vector2(_sidewaysSpeed, holdLevel ? 0f : _playerBody.linearVelocity.y);
                _sidewaysSpeed = Mathf.MoveTowards(_sidewaysSpeed, 0f, _sidewaysDeceleration * Time.fixedDeltaTime);
                if (_sidewaysSpeed == 0f) PlayerVariables.IsBeingPushed = false;
            }
        }

        /// <summary>Returns false while a sideways push is still running, so staying in contact doesn't restart it.</summary>
        public bool ApplyBounceForce(Vector2 force, bool sideways = false)
        {
            if (sideways)
            {
                if (_sidewaysSpeed != 0f) return false;
                _sidewaysSpeed = force.x * sidewaysSpeedMultiplier;
            }
            else
            {
                _launch = force;
                _launchPending = true;
            }

            PlayerVariables.IsBeingPushed = true;
            return true;
        }
    }
}
