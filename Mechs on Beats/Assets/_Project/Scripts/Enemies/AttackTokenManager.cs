using NeonRhythmBrawl.Combat;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Scene service around <see cref="AttackTokenPool"/>: at most N enemies attack at once, the rest hold
    /// back, so crowds pressure the player without swarming. Tokens come back after an attack or a stagger.
    /// </summary>
    public class AttackTokenManager : MonoBehaviour
    {
        public static AttackTokenManager Instance { get; private set; }

        [SerializeField] private int maxTokens = 2;

        private AttackTokenPool pool;

        public int InUse => pool.Count;

        private void Awake()
        {
            Instance = this;
            pool = new AttackTokenPool(maxTokens);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnValidate()
        {
            if (pool != null) pool.Capacity = maxTokens;
        }

        public bool TryAcquire(Object attacker) => pool.TryAcquire(attacker.GetInstanceID());
        public void Release(Object attacker) => pool.Release(attacker.GetInstanceID());
        public bool Holds(Object attacker) => pool.Holds(attacker.GetInstanceID());
    }
}
