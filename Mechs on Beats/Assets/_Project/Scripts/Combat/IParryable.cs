namespace NeonRhythmBrawl.Combat
{
    /// <summary>An attacker that can be parried: it gets stunned when its hit is deflected.</summary>
    public interface IParryable
    {
        void OnParried(bool onBeat);
    }
}
