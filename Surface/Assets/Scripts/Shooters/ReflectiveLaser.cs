namespace Shooters
{
    /// <summary>
    /// Always-on laser built for two bounces. The beam straight from the source is harmless (it only breaks
    /// barriers and powers receivers); once bounced it kills. A receiver hit after the second bounce completes
    /// the puzzle.
    /// </summary>
    public class ReflectiveLaser : LaserBase
    {
        protected override int MaxReflections => 2;
        protected override bool MainBeamKills => false;
    }
}
