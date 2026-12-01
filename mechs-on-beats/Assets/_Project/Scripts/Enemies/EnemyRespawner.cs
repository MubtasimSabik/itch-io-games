using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Sandbox stand-in for the wave spawner: a fixed set of enemies that come back at a spawn point a few
    /// seconds after dying. Enemies are reused (deactivated and respawned), never destroyed.
    /// </summary>
    public class EnemyRespawner : MonoBehaviour
    {
        [SerializeField] private EnemyController[] enemies;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private float respawnDelay = 3f;

        private readonly List<(EnemyController enemy, float at)> pending = new List<(EnemyController, float)>();
        private int nextPoint;

        public EnemyController[] Enemies => enemies;

        /// <summary>Replace the managed set (debug enemy swapper). Pending respawns of the old set are dropped.</summary>
        public void SetEnemies(EnemyController[] list)
        {
            enemies = list;
            pending.Clear();
        }

        private void OnEnable() => GameEvents.OnEnemyKilled += OnKilled;
        private void OnDisable() => GameEvents.OnEnemyKilled -= OnKilled;

        private void OnKilled(GameObject go)
        {
            foreach (var e in enemies)
                if (e != null && e.gameObject == go)
                    pending.Add((e, Time.time + respawnDelay));
        }

        private void Update()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].at || pending[i].enemy.gameObject.activeSelf) continue;
                var point = spawnPoints[nextPoint++ % spawnPoints.Length];
                pending[i].enemy.Respawn(point.position);
                pending.RemoveAt(i);
            }
        }
    }
}
