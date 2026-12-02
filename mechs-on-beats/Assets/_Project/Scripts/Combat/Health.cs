using System;
using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>Hit points shared by the player and enemies. UI and death logic listen to the events.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private float max = 100f;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Normalized => max > 0f ? Current / max : 0f;
        /// <summary>Takes damage but never drops below 1 HP (the tutorial's dummy mech, the player in the tutorial).</summary>
        public bool CannotDie { get; set; }

        /// <summary>(current, max)</summary>
        public event Action<float, float> Changed;
        public event Action Died;

        private void Awake()
        {
            Current = max;
        }

        public void SetMax(float value, bool refill = true)
        {
            max = Mathf.Max(1f, value);
            if (refill) Current = max;
            Changed?.Invoke(Current, max);
        }

        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Max(CannotDie ? Mathf.Min(1f, Current) : 0f, Current - amount);
            Changed?.Invoke(Current, max);
            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(max, Current + amount);
            Changed?.Invoke(Current, max);
        }

        public void Refill()
        {
            Current = max;
            Changed?.Invoke(Current, max);
        }
    }
}
