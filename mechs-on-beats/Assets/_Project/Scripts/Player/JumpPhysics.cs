namespace NeonRhythmBrawl.Player
{
    /// <summary>Converts designer-facing jump height/time into gravity and launch speed.</summary>
    public static class JumpPhysics
    {
        public static float Gravity(float height, float timeToApex) => 2f * height / (timeToApex * timeToApex);
        public static float LaunchVelocity(float height, float timeToApex) => 2f * height / timeToApex;
    }
}
