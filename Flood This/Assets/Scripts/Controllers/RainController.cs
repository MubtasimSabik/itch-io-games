using Mechanics;
using UnityEngine;

namespace Controllers
{
    public class RainController : MonoBehaviour
    {
        public GameObject rainDropPrefab;
        public float spawnInterval = 0.7f;
        public float minX = -3f, maxX = 3f;
        public float spawnY = 4f;
    
        public float startDelay = 5f;
        public float dropSpeed = 5f;

        private float _delayTimer;
        private bool _rainStarted;
        private float _timer;

        private bool _raining;

        public void StartRain(float interval)
        {
            spawnInterval = interval;
            _raining = true;
            _timer = 0f; 
        }

        public void StopRain()
        {
            _raining = false;
            _timer = 0f;
        }


        private void Update()
        {
            if (!_rainStarted)
            {
                _delayTimer += Time.deltaTime;
                if (_delayTimer >= startDelay)
                    _rainStarted = true;
                else
                    return;
            }

            if (!_raining) return;

            _timer += Time.deltaTime;
            if (!(_timer >= spawnInterval)) return;
            SpawnRainDrop();
            _timer = 0;
        }


    
        void SpawnRainDrop()
        {
            var x = Random.Range(minX, maxX);
            var spawnPos = new Vector2(x, spawnY);

            var drop = Instantiate(rainDropPrefab, spawnPos, Quaternion.identity)
                .GetComponent<RainDropBehavior>();
            drop.Init(dropSpeed);
        
            // GameObject drop = Instantiate(rainDropPrefab, spawnPos, Quaternion.identity);
            // drop.GetComponent<RainDropScript>().dropSpeed = dropSpeed; 
        }
    }
}