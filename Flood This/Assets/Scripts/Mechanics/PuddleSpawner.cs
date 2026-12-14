using System.Collections.Generic;
using System.Linq;
using Managers;
using UnityEngine;

namespace Mechanics
{
    public class PuddleSpawner : MonoBehaviour
    {
        [Header("Prefabs & Spawn Points")]
        [SerializeField] private GameObject smallPuddlePrefab;
        [SerializeField] private GameObject longPuddlePrefab;
        [SerializeField] private GameObject puddleWithWavesPrefab;
        [SerializeField] private GameObject puddleMiddlePrefab;
    
        [SerializeField] private Transform longPuddleSpawnPoint;
        [SerializeField] private Transform wavePuddleSpawnPoint;
        [SerializeField] private Transform[] puddleSpawnPoints;

        [Header("Drop Settings")]
        [SerializeField] private int dropsPerPuddle = 5;
        [SerializeField] private int maxSmallPuddles = 5;
        [SerializeField] private float stackHeightOffset = 0.5f;
        [SerializeField] private int dropsPerWaveLayer = 8;
        [Tooltip("Once the water surface reaches this height the rain stops for good.")]
        [SerializeField] private float floodTopY = 1.88f;

        private int _smallDropCount;
        private int _postLongPuddleDropCount;
        private int _puddleCount;
        private bool _longPuddleFormed;

        private readonly List<GameObject> _spawnedSmallPuddles = new();
        private readonly List<int> _usedSpawnIndices = new();
    
        private GameObject _basePuddle;
        private GameObject _currentContactPoint;

        public static PuddleSpawner Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(gameObject);
        }

        private void Start()
        {
            _currentContactPoint = gameObject; 
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.CompareTag("Drop")) return;

            if (!_longPuddleFormed)
            {
                HandleSmallPuddleDrop();
            }
            else
            {
                HandleLongPuddleDrop();
            }
        }

        private void HandleSmallPuddleDrop()
        {
            _smallDropCount++;

            if (_smallDropCount < dropsPerPuddle || _puddleCount >= maxSmallPuddles) return;

            _smallDropCount = 0;
            SpawnSmallPuddle();

            if (_puddleCount >= maxSmallPuddles)
            {
                UpgradeToLongPuddle();
            }
        }

        private void HandleLongPuddleDrop()
        {
            _postLongPuddleDropCount++;

            if (_postLongPuddleDropCount < dropsPerWaveLayer) return;

            if (_currentContactPoint == gameObject)
            {
                ReplaceWithWavePuddle();
            }
            else
            {
                AddStackedWaveLayer();
            }

            _postLongPuddleDropCount = 0;
        }

        private void SpawnSmallPuddle()
        {
            if (puddleSpawnPoints.Length == 0) return;

            int index;
            do
            {
                index = Random.Range(0, puddleSpawnPoints.Length);
            } while (_usedSpawnIndices.Contains(index) && _usedSpawnIndices.Count < puddleSpawnPoints.Length);

            if (_usedSpawnIndices.Contains(index)) return;

            _usedSpawnIndices.Add(index);
            var puddle = Instantiate(smallPuddlePrefab, puddleSpawnPoints[index].position, Quaternion.identity);
            _spawnedSmallPuddles.Add(puddle);
            _puddleCount++;
        }

        private void UpgradeToLongPuddle()
        {
            foreach (var puddle in _spawnedSmallPuddles.Where(p => p != null))
            {
                Destroy(puddle);
            }

            _spawnedSmallPuddles.Clear();
            _usedSpawnIndices.Clear();

            _basePuddle = Instantiate(longPuddlePrefab, longPuddleSpawnPoint.position, Quaternion.identity);
            _longPuddleFormed = true;
        }

        private void ReplaceWithWavePuddle()
        {
            if (_basePuddle == null) return;

            Destroy(_basePuddle);
            _basePuddle = Instantiate(puddleWithWavesPrefab, wavePuddleSpawnPoint.position, Quaternion.identity);
            _currentContactPoint = _basePuddle;
        
            var contact = _basePuddle.GetComponent<PuddleContactPoint>();
            if (contact != null)
                contact.Setup(this);
        }

        private void AddStackedWaveLayer()
        {
            if (_currentContactPoint == null) return;

            var oldPos = _currentContactPoint.transform.position;

            Destroy(_currentContactPoint);
            Instantiate(puddleMiddlePrefab, oldPos, Quaternion.identity);

            var newWavePos = oldPos + new Vector3(0f, stackHeightOffset, 0f);
            _basePuddle = Instantiate(puddleWithWavesPrefab, newWavePos, Quaternion.identity);
            _currentContactPoint = _basePuddle;
        
            var contact = _basePuddle.GetComponent<PuddleContactPoint>();
            if (contact != null)
                contact.Setup(this);
       
            if (newWavePos.y >= floodTopY)
            {
                StopRainOnly();
            }
        }
        private void StopRainOnly()
        {
            var weather = FindFirstObjectByType<WeatherManager>();
            if (weather != null)
                weather.ForceCalmWeather();
        }
        
        public void RegisterDropHit()
        {
            //Debug.Log("RegisterDropHit called");
            if (!_longPuddleFormed)
            {
                HandleSmallPuddleDrop();
            }
            else
            {
                HandleLongPuddleDrop();
            }
        }
    
        public Transform CurrentContactPoint => _currentContactPoint?.transform;

    }
}
