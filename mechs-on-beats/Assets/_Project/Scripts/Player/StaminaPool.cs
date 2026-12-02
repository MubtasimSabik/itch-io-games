using System;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// The player's stamina (developer design 2026-12-02): actions cost it (punch, kick, jump), it refills over time
    /// while he isn't acting. Plain C# so it can be unit tested; PlayerController owns one and decides when to spend
    /// and when to regenerate.
    /// </summary>
    public class StaminaPool
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;

        public event Action Changed;

        public StaminaPool(float max)
        {
            Max = Math.Max(0f, max);
            Current = Max;
        }

        /// <summary>Enough for an action costing <paramref name="cost"/>.</summary>
        public bool Has(float cost) => Current >= cost;

        /// <summary>Spends <paramref name="cost"/> if there's enough; false (and nothing spent) if not.</summary>
        public bool TrySpend(float cost)
        {
            if (cost <= 0f) return true;
            if (Current < cost) return false;
            Current -= cost;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Adds <paramref name="amount"/>, up to the maximum.</summary>
        public void Regenerate(float amount)
        {
            if (amount <= 0f || Current >= Max) return;
            Current = Math.Min(Max, Current + amount);
            Changed?.Invoke();
        }

        public void Refill()
        {
            Current = Max;
            Changed?.Invoke();
        }

        /// <summary>A new maximum (tuning changed); keeps the same fraction full.</summary>
        public void SetMax(float max)
        {
            float fraction = Normalized;
            Max = Math.Max(0f, max);
            Current = Max * fraction;
            Changed?.Invoke();
        }
    }
}
