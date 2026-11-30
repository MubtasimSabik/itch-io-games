using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>All player movement feel numbers. Edit the asset in Play mode; changes apply live.</summary>
    [CreateAssetMenu(menuName = "NRB/Movement Tuning", fileName = "MovementTuning")]
    public class MovementTuning : ScriptableObject
    {
        [Header("Run")]
        [SerializeField] private float maxRunSpeed = 9f;
        [SerializeField] private float groundAcceleration = 80f;
        [SerializeField] private float groundDeceleration = 90f;
        [SerializeField] private float airAcceleration = 50f;
        [SerializeField] private float airDeceleration = 25f;

        [Header("Jump")]
        [Tooltip("Peak height of a full (held) jump, in metres.")]
        [SerializeField] private float jumpHeight = 3.2f;
        [Tooltip("Seconds from takeoff to the peak of a full jump. Lower = snappier, heavier gravity.")]
        [SerializeField] private float timeToApex = 0.38f;
        [Tooltip("Gravity multiplier while falling. >1 makes the fall faster than the rise, which feels less floaty.")]
        [SerializeField] private float fallGravityMultiplier = 1.8f;
        [Tooltip("Upward speed is multiplied by this when jump is released early (variable jump height).")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.45f;
        [SerializeField] private float maxFallSpeed = 22f;

        [Header("Forgiveness")]
        [Tooltip("Jump still allowed this long after walking off a ledge.")]
        [SerializeField] private float coyoteTime = 0.1f;
        [Tooltip("A jump pressed this long before landing still fires on landing.")]
        [SerializeField] private float jumpBufferTime = 0.1f;
        [SerializeField] private float dashBufferTime = 0.1f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 24f;
        [SerializeField] private float dashDuration = 0.14f;
        [Tooltip("Ground dash cooldown. Air dash is limited to one per airtime instead.")]
        [SerializeField] private float dashCooldown = 0.25f;

        [Header("Platforms")]
        [Tooltip("Down + Jump on a one-way platform ignores platforms for this long.")]
        [SerializeField] private float dropThroughTime = 0.25f;
        [SerializeField] private float groundProbeDistance = 0.1f;
        [Tooltip("Ledge assist: if not rising and your feet are this far below a one-way platform's top while over it, " +
                 "you're popped up onto it instead of falling through. 0 disables.")]
        [SerializeField] private float platformSnapUpHeight = 0.45f;

        public float MaxRunSpeed => maxRunSpeed;
        public float GroundAcceleration => groundAcceleration;
        public float GroundDeceleration => groundDeceleration;
        public float AirAcceleration => airAcceleration;
        public float AirDeceleration => airDeceleration;
        public float JumpHeight => jumpHeight;
        public float TimeToApex => timeToApex;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float MaxFallSpeed => maxFallSpeed;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float DashBufferTime => dashBufferTime;
        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float DashCooldown => dashCooldown;
        public float DropThroughTime => dropThroughTime;
        public float GroundProbeDistance => groundProbeDistance;
        public float PlatformSnapUpHeight => platformSnapUpHeight;

        // Designers think in height and time; physics needs gravity and launch speed.
        // From h = v*t/2 and v = g*t at the apex.
        public float Gravity => JumpPhysics.Gravity(jumpHeight, timeToApex);
        public float JumpVelocity => JumpPhysics.LaunchVelocity(jumpHeight, timeToApex);
    }
}
