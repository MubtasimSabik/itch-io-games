using UnityEngine;

namespace Mechanics
{
    public class MiniPuddleSpawner : MonoBehaviour
    {
        [Header("Prefab & Spawn Point")]
        [SerializeField] private GameObject smallPuddlePrefab;
        [SerializeField] public Transform spawnPoint;

        [Header("Drop Settings")]
        [SerializeField] private int dropsPerMiniPuddle = 3;

        private int _dropCount;
        private bool _puddleSpawned;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.CompareTag("Drop") || _puddleSpawned) return;

            _dropCount++;

            if (_dropCount >= dropsPerMiniPuddle)
            {
                SpawnMiniPuddle();
                _puddleSpawned = true;
            }
        }

        private void SpawnMiniPuddle()
        {
            if (spawnPoint == null) return;

            Instantiate(smallPuddlePrefab, spawnPoint.position, Quaternion.identity);
        }
    }
}