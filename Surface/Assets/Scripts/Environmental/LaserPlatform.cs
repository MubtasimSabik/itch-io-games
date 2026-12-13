using UnityEngine;
using Switches;

namespace Environmental
{
    public class LaserPlatform : MonoBehaviour
    {
        public Transform platform; // Assign the platform in the Inspector
        public float amplitude = 2f;  // Height difference
        public float speed = 1f;      // Movement speed

        public LaserReceiver laserReceiver; // Reference to the LaserReceiver

        private Vector3 _startPosition;

        void Start()
        {
            _startPosition = platform.position; // Store initial position
        }

        void FixedUpdate()
        {
            // Move only if the LaserReceiver is activated
            if (laserReceiver != null && laserReceiver.isActivated)
            {
                float offset = Mathf.Sin(Time.time * speed) * amplitude;
                platform.position = _startPosition + Vector3.up * offset;
            }
        }
    }
}