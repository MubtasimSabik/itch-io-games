
using UnityEngine;

namespace Environmental
{
    public class FloatingPlatforms : MonoBehaviour
    {
        public AudioClip platformAudioClip;
        
        private AudioSource _platformAudio;
        
        private float _soundTimer;
        public float soundInterval = 3f;
        
        public Transform[] platforms; // Assign all 4 platforms in the inspector
        public float amplitude = 2f;  // Height difference
        public float speed = 1f;      // Movement speed

        private Vector3[] _startPositions;

        void Start()
        {
            _platformAudio = transform.Find("Platform_Audio").GetComponent<AudioSource>();
            //_platformAudio.clip = platformAudioClip;
            
            _startPositions = new Vector3[platforms.Length];

            // Store initial positions
            for (var i = 0; i < platforms.Length; i++)
            {
                _startPositions[i] = platforms[i].position;
            }
        }

        void FixedUpdate()
        {
            var offset = Mathf.Sin(Time.time * speed) * amplitude;

            for (var i = 0; i < platforms.Length; i++)
            {
                float direction = (i % 2 == 0) ? 1 : -1; // 1 for 1 & 3, -1 for 2 & 4
                platforms[i].position = _startPositions[i] + Vector3.up * (offset * direction);
            }
            
            _soundTimer += Time.fixedDeltaTime;
            if (_soundTimer >= soundInterval)
            {
                _platformAudio.PlayOneShot(platformAudioClip);
                _soundTimer = 0f;
            }
        }

    }
}
