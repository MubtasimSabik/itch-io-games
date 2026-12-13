using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Reuses enemies per prefab instead of instantiating a rigged, animated mech mid-fight (the biggest frame spike in
    /// combat, worst on WebGL). An instance is free while its GameObject is inactive: grunts switch themselves off once
    /// their death has played, and <see cref="ReleaseAll"/> switches off the rest (bosses' bodies) between rounds.
    /// <see cref="EnemyController.Respawn"/> brings one back clean. Plain C#: the owner (a director) drives it.
    /// </summary>
    public class EnemyPool
    {
        // Parked far below the level while switched off, so a prewarmed one never shows or touches anything.
        private static readonly Vector3 ParkPosition = new Vector3(0f, -500f, 0f);

        private readonly Dictionary<GameObject, List<EnemyController>> pools = new Dictionary<GameObject, List<EnemyController>>();

        /// <summary>Instances of <paramref name="prefab"/> made so far (free or in use).</summary>
        public int CountOf(GameObject prefab) => pools.TryGetValue(prefab, out var list) ? list.Count : 0;

        /// <summary>
        /// Makes one more switched-off instance if fewer than <paramref name="target"/> exist. Returns true when it
        /// made one, so a caller can spread prewarming over frames.
        /// </summary>
        public bool PrewarmOne(GameObject prefab, int target)
        {
            if (prefab == null || CountOf(prefab) >= target) return false;
            var enemy = Create(prefab, ParkPosition);
            if (enemy == null) return false;
            enemy.gameObject.SetActive(false);
            return true;
        }

        /// <summary>A free instance brought back to life at <paramref name="position"/> (a new one if none is free).</summary>
        public EnemyController Get(GameObject prefab, Vector3 position)
        {
            if (prefab == null) return null;
            EnemyController enemy = null;
            if (pools.TryGetValue(prefab, out var list))
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i] == null) { list.RemoveAt(i); continue; }
                    if (!list[i].gameObject.activeSelf) { enemy = list[i]; break; }
                }
            }
            if (enemy == null) enemy = Create(prefab, position);
            if (enemy != null) enemy.Respawn(position);
            return enemy;
        }

        /// <summary>Switches every instance off (all free again), e.g. to clear the bodies between rounds.</summary>
        public void ReleaseAll()
        {
            foreach (var list in pools.Values)
                foreach (var enemy in list)
                    if (enemy != null && enemy.gameObject.activeSelf) enemy.gameObject.SetActive(false);
        }

        private EnemyController Create(GameObject prefab, Vector3 position)
        {
            var go = Object.Instantiate(prefab, position, Quaternion.identity);
            var enemy = go.GetComponent<EnemyController>();
            if (enemy == null)
            {
                Debug.LogWarning($"[EnemyPool] {prefab.name} has no EnemyController.", prefab);
                Object.Destroy(go);
                return null;
            }
            if (!pools.TryGetValue(prefab, out var list)) pools[prefab] = list = new List<EnemyController>();
            list.Add(enemy);
            return enemy;
        }
    }
}
