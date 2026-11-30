namespace NeonRhythmBrawl.Combat
{
    /// <summary>Frame data is authored at 60 fps regardless of the actual frame rate.</summary>
    public static class FrameTime
    {
        public static float ToSeconds(int frames) => frames / AttackData.FramesPerSecond;

        /// <summary>Position of a frame inside the attack, 0..1, used to place animation events.</summary>
        public static float Normalized(int frame, int totalFrames) => totalFrames <= 0 ? 0f : (float)frame / totalFrames;
    }
}
