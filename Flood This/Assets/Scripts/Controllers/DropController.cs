using Mechanics;
using UnityEngine;

namespace Controllers
{
    public class DropController : MonoBehaviour
    {
        public GameObject rainDropPrefab;
        public Transform primarySpawnPoint;
        public Transform secondarySpawnPoint;

        public float spawnInterval = 0.7f;
        public float secondaryDelay = 0.15f; 
        public float dropSpeed = 3f;

        private float _timer;
        private bool _secondaryPending;
        private float _secondaryTimer;

        private void Update()
        {
            _timer += Time.deltaTime;

            if (_timer >= spawnInterval)
            {
                SpawnDrop(primarySpawnPoint);
                _secondaryPending = true;
                _secondaryTimer = 0f;
                _timer = 0f;
            }

            if (_secondaryPending)
            {
                _secondaryTimer += Time.deltaTime;
                if (_secondaryTimer >= secondaryDelay)
                {
                    SpawnDrop(secondarySpawnPoint);
                    _secondaryPending = false;
                }
            }
        }

        private void SpawnDrop(Transform spawnPoint)
        {
            var drop = Instantiate(rainDropPrefab, spawnPoint.position, Quaternion.identity)
                .GetComponent<RainDropBehavior>();
            drop.Init(dropSpeed);
        }
    }
}
