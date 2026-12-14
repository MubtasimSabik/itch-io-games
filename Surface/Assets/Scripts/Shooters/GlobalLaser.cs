namespace Shooters
{
    /// <summary>
    /// The sweeping laser (moved by GlobalLaserMover). It can't bounce: it breaks every barrier it touches,
    /// reflect barriers included, and kills.
    /// </summary>
    public class GlobalLaser : LaserBase
    {
        public bool isLaserActive = true;

        protected override int MaxReflections => 0;
        protected override bool IsFiring => isLaserActive && Line.enabled;
    }
}
