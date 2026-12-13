
using UnityEngine;

namespace Environmental
{
    public class RampController : MonoBehaviour
    {
        
        public AudioClip rampAudioClip; 
        private AudioSource _rampAudio;
        
        public GameObject rampClosed; // Reference to the closed ramp prefab
        public GameObject rampOpened; // Reference to the opened ramp prefab
        private Animator _animator;   // Reference to the Animator component

        private bool _isOpen; // Tracks the current state of the ramp

        private static readonly int OpenRampTrigger = Animator.StringToHash("OpenRamp");
        private static readonly int CloseRampTrigger = Animator.StringToHash("CloseRamp");

        void Start()
        {
            _rampAudio = transform.Find("DrawBridge_Audio").GetComponent<AudioSource>();

            // Ensure the closed ramp is active and the open ramp is inactive at the start
            if (rampClosed != null) rampClosed.SetActive(true);
            if (rampOpened != null) rampOpened.SetActive(false);

            // Get the Animator component
            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                //Debug.LogError("Animator not found on RampController GameObject.");
            }
        }

        // Open the ramp
        public void OpenRamp()
        {
            if (!_isOpen && rampClosed != null && rampOpened != null)
            {
                _animator.SetTrigger(OpenRampTrigger); // Trigger the opening animation
                _isOpen = true;
                _rampAudio.PlayOneShot(rampAudioClip);
                Invoke(nameof(SwitchToOpenedState), 1.5f); // Adjust timing to match animation length
                //Debug.Log("Ramp opening triggered.");
            }
        }

        // Close the ramp
        public void CloseRamp()
        {
            if (_isOpen && rampClosed != null && rampOpened != null)
            {
                _isOpen = false;
                rampOpened.SetActive(false);
                _rampAudio.PlayOneShot(rampAudioClip);
                Invoke(nameof(SwitchToClosedState), 1.5f); // Adjust timing to match animation length
                _animator.SetTrigger(CloseRampTrigger); // Trigger the closing animation
                //Debug.Log("Ramp closing triggered.");
            }
        }

        private void SwitchToOpenedState()
        {
            if (rampClosed != null) rampClosed.SetActive(false);
            if (rampOpened != null) rampOpened.SetActive(true);
            // Debug.Log("Ramp is now fully open.");
        }

        private void SwitchToClosedState()
        {
            if (rampClosed != null) rampClosed.SetActive(true);
            if (rampOpened != null) rampOpened.SetActive(false);
            // Debug.Log("Ramp is now fully closed.");
        }
    }
}
