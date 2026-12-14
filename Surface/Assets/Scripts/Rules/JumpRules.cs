namespace Player
{
    /// <summary>When a jump happens, given the timing windows from PlayerMovementSettings.</summary>
    public static class JumpRules
    {
        /// <summary>
        /// A jump happens when jump was pressed within the buffer window (so a press just before landing counts)
        /// and the player was on the ground within the coyote window (so a press just after running off a ledge
        /// counts). Times are in seconds; use negative infinity for "never".
        /// </summary>
        public static bool ShouldJump(float now, float lastPressTime, float lastGroundedTime, float bufferTime, float coyoteTime)
        {
            return now - lastPressTime <= bufferTime && now - lastGroundedTime <= coyoteTime;
        }
    }
}
