using UnityEngine;

namespace Switches
{
    public class TrickPressurePad : MonoBehaviour
    {
        public AudioClip platformAudioClip; 
        private AudioSource _platformAudio;
        
        public GameObject platform; // The platform whose collider will be disabled

        private Animator _animator;
        private bool _isTriggered ; // Ensures it only triggers once
        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>();
            _platformAudio = transform.Find("Platform_Audio").GetComponent<AudioSource>();


            if (platform == null)
            {
                //Debug.LogError("TrickPressurePad: No platform assigned!");
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isTriggered) return; // Only trigger once

            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isTriggered = true;
                DisablePlatformCollider();
                UpdateAnimatorState();
                //Debug.Log("Trick Pressure Pad activated!");
            }
        }

        private void DisablePlatformCollider()
        {
            if (platform != null)
            {
                _platformAudio.PlayOneShot(platformAudioClip);
                BoxCollider2D component = platform.GetComponent<BoxCollider2D>();
                if (component != null)
                {
                    component.enabled = false; // Disable the collider
                }
                else
                {
                    //Debug.LogError("TrickPressurePad: No BoxCollider2D found on the platform!");
                }
            }
        }

        private void UpdateAnimatorState()
        {
            if (_animator != null)
            {
                _animator.SetBool(IsPressed, true);
            }
        }
    }
}