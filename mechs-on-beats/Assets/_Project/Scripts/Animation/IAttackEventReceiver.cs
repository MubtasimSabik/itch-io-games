namespace NeonRhythmBrawl.Animation
{
    /// <summary>Combat side of the animation events written by NRB/Sync Attack Events.</summary>
    public interface IAttackEventReceiver
    {
        void OnHitboxOn();
        void OnHitboxOff();
        void OnComboWindowOpen();
    }
}
