using System.Collections;
using UnityEngine;

namespace Controllers
{
    public class CloudController : MonoBehaviour
    {
        public enum CloudMode { White, Grey }
        public CloudMode currentMode = CloudMode.Grey;

        public GameObject[] whiteClouds;
        public GameObject[] greyClouds;
        public float[] yPositions;

        public Transform spawnPointLeft;
        public float minSpawnInterval = 3f;
        public float maxSpawnInterval = 7f;

        private int _lastYIndex = -1;
        private int _lastCloudIndex = -1;

        void Start()
        {
            StartCoroutine(SpawnCloudsRoutine());
        }

        private IEnumerator SpawnCloudsRoutine()
        {
            while (true)
            {
                SpawnCloud();
                var waitTime = Random.Range(minSpawnInterval, maxSpawnInterval);
                yield return new WaitForSeconds(waitTime);
            }
        }

        void SpawnCloud()
        {
            var currentClouds = currentMode == CloudMode.White ? whiteClouds : greyClouds;
            if (currentClouds.Length == 0) return;

            int index;
            do
            {
                index = Random.Range(0, currentClouds.Length);
            }
            while (index == _lastCloudIndex && currentClouds.Length > 1);

            _lastCloudIndex = index;

            int yIndex;
            do
            {
                yIndex = Random.Range(0, yPositions.Length);
            }
            while (yIndex == _lastYIndex && yPositions.Length > 1);

            _lastYIndex = yIndex;

            var randomY = yPositions[yIndex];
            var position = spawnPointLeft.position;
            var spawnPosition = new Vector3(position.x, randomY, position.z);

            Instantiate(currentClouds[index], spawnPosition, Quaternion.identity);
        }

        public void SetCloudMode(CloudMode mode)
        {
            currentMode = mode;
        }
    }
}