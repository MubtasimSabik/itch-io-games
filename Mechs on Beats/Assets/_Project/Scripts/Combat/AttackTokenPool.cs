using System.Collections.Generic;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Crowd control core: only a few attackers may hold a token (be allowed to swing) at once.
    /// Plain C# so the allocation rules are unit-tested; AttackTokenManager is the scene-facing shell.
    /// </summary>
    public class AttackTokenPool
    {
        private readonly HashSet<int> holders = new HashSet<int>();

        public int Capacity { get; set; }
        public int Count => holders.Count;

        public AttackTokenPool(int capacity)
        {
            Capacity = capacity;
        }

        public bool Holds(int id) => holders.Contains(id);

        /// <summary>True if the attacker already holds a token or one was free.</summary>
        public bool TryAcquire(int id)
        {
            if (holders.Contains(id)) return true;
            if (holders.Count >= Capacity) return false;
            holders.Add(id);
            return true;
        }

        public void Release(int id) => holders.Remove(id);

        public void Clear() => holders.Clear();
    }
}
