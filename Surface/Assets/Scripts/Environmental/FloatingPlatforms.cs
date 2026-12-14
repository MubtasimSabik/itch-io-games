
using UnityEngine;

namespace Environmental
{
    /// <summary>
    /// Bobs its platforms up and down (neighbours in opposite directions). Each platform moves on a kinematic
    /// Rigidbody2D in physics time, so the player standing on one is carried by the physics engine.
    /// </summary>
    public class FloatingPlatforms : MonoBehaviour
    {
        public AudioClip platformAudioClip;
        
        private AudioSource _platformAudio;
        
        private float _soundTimer;
        public float soundInterval = 3f;
        
        public Transform[] platforms; // Assign all 4 platforms in the inspector
        public float amplitude = 2f;  // Height difference
        public float speed = 1f;      // Movement speed

        private Vector2[] _startPositions;
        private Rigidbody2D[] _bodies;

        void Start()
        {
            _platformAudio = transform.Find("Platform_Audio").GetComponent<AudioSource>();
            //_platformAudio.clip = platformAudioClip;
            
            _startPositions = new Vector2[platforms.Length];
            _bodies = new Rigidbody2D[platforms.Length];
            for (var i = 0; i < platforms.Length; i++)
            {
                _bodies[i] = MovingPlatformBody.Ensure(platforms[i].gameObject);
                _startPositions[i] = _bodies[i].position;
            }
        }

        void FixedUpdate()
        {
            var offset = Mathf.Sin(Time.time * speed) * amplitude;

            for (var i = 0; i < platforms.Length; i++)
            {
                float direction = (i % 2 == 0) ? 1 : -1; // 1 for 1 & 3, -1 for 2 & 4
                _bodies[i].MovePosition(_startPositions[i] + Vector2.up * (offset * direction));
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
