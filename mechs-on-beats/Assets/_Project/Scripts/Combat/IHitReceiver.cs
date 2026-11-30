namespace NeonRhythmBrawl.Combat
{
    /// <summary>Owner-side reaction to a hit (health, knockback, state change).</summary>
    public interface IHitReceiver
    {
        void ReceiveHit(in DamageInfo info);
    }
}
