namespace NeonRhythmBrawl.Combat
{
    /// <summary>Owner-side reaction to a hit (health, knockback, state change), including guarding it.</summary>
    public interface IHitReceiver
    {
        HitResult ReceiveHit(in DamageInfo info);
    }
}
