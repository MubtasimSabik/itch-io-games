using UnityEngine;

namespace Player
{
    /// <summary>Movement and jump tuning for the player, in one asset so the feel can be adjusted in the Inspector.</summary>
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "Surface/Player Movement Settings")]
    public class PlayerMovementSettings : ScriptableObject
    {
        [Header("Running")]
        [Tooltip("Top running speed (units per second).")]
        public float maxSpeed = 30f;
        [Tooltip("How fast the player speeds up on the ground (units per second, per second).")]
        public float groundAcceleration = 400f;
        [Tooltip("How fast the player stops on the ground after letting go.")]
        public float groundDeceleration = 500f;
        [Tooltip("Speeding up and turning in the air. Lower than on the ground so jumps keep their arc.")]
        public float airAcceleration = 200f;
        [Tooltip("Slowing down in the air when no direction is held.")]
        public float airDeceleration = 120f;

        [Header("Jumping")]
        [Tooltip("Upward speed at the start of a jump.")]
        public float jumpSpeed = 20f;
        [Tooltip("A jump still works this long after running off a ledge (seconds).")]
        public float coyoteTime = 0.1f;
        [Tooltip("A jump pressed this long before landing still happens on landing (seconds).")]
        public float jumpBufferTime = 0.12f;
        [Tooltip("Letting go of jump while rising multiplies the upward speed by this, for short hops. 1 = no short hops.")]
        [Range(0f, 1f)] public float jumpReleaseMultiplier = 0.5f;

        [Header("Gravity (multiples of the Rigidbody's gravity scale)")]
        public float risingGravityMultiplier = 1.5f;
        public float fallingGravityMultiplier = 2f;
    }
}
