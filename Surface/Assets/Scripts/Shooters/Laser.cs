namespace Shooters
{
    /// <summary>
    /// Laser switched on and off from outside (a pressure plate toggles its LineRenderer). Bounces once off a
    /// reflect barrier; a receiver hit by the bounced beam completes the puzzle.
    /// </summary>
    public class Laser : LaserBase
    {
        protected override int MaxReflections => 1;
    }
}
