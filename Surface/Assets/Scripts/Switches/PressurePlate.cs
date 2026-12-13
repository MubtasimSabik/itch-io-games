

using Environmental;
using UnityEngine;

namespace Switches
{
    public class PressurePlate : MonoBehaviour
    {
        private Animator _animator; // Reference to the Animator component
        private bool _isPressed; // State tracking for the pressure plate
        public GateController gate;
        public AudioClip gateClip;
        private AudioSource _gateAudio;
        //private bool _gateSoundPlayed;
        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>(); // Get the Animator component
            _gateAudio = transform.Find("Gate_Audio").GetComponent<AudioSource>();
            //_gateSoundPlayed = false;
        }

        // private void OnTriggerEnter2D(Collider2D other)
        // {
        //     if (other.CompareTag("Player") || other.CompareTag("Enemy"))
        //     {
        //         _isPressed = true;
        //         UpdateAnimatorState();
        //
        //         if (gate != null)
        //         {
        //             gate.OpenGate(); // Disable the gate collider
        //         }
        //
        //         //Debug.Log("Pad is activated");
        //     }
        // }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_isPressed) return;
            Rigidbody2D rb = other.attachedRigidbody;
            
            if ((rb != null && rb.CompareTag("Player")) || other.CompareTag("Enemy") && !_isPressed)
            {
                _isPressed = true;
                UpdateAnimatorState();

                if (gate != null)
                {
                    gate.OpenGate(); // Disable the gate collider
                    _gateAudio.PlayOneShot(gateClip);
                }

                //Debug.Log("Pad is activated");
            }
            
            // if (_isPressed)
            // {
            //     // Ensure the animator remains in the fully pressed state while an object is on the plate
            //     UpdateAnimatorState();
            // }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Rigidbody2D rb = other.attachedRigidbody;
            
            if ((rb != null && rb.CompareTag("Player")) || other.CompareTag("Enemy") && _isPressed)
            {
                _isPressed = false;
                UpdateAnimatorState();

                if (gate != null)
                {
                    gate.CloseGate(); // Re-enable the gate collider
                    _gateAudio.PlayOneShot(gateClip);
                }

                //Debug.Log("Pad is deactivated");
            }
        }

        private void UpdateAnimatorState()
        {
            _animator.SetBool(IsPressed, _isPressed);
        }
    }
}
