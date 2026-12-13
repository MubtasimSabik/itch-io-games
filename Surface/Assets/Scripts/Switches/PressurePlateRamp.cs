using Environmental;
using UnityEngine;

namespace Switches
{
    public class PressurePlateRamp : MonoBehaviour
    {
        public RampController rampController; // Reference to the RampController script
        private Animator _animator; // Reference to the Animator component
        private bool _isPressed; // State tracking for the pressure plate
        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>(); // Get the Animator component
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = true;
                UpdateAnimatorState();

                if (rampController)
                {
                    rampController.OpenRamp(); // Trigger the ramp opening
                }

                //Debug.Log("Pressure pad activated.");
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_isPressed)
            {
                // Ensure the animator remains in the fully pressed state while an object is on the plate
                UpdateAnimatorState();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = false;
                UpdateAnimatorState();

                if (rampController)
                {
                    rampController.CloseRamp(); // Trigger the ramp closing
                }

                //Debug.Log("Pressure pad deactivated.");
            }
        }

        private void UpdateAnimatorState()
        {
            if (_animator != null)
            {
                _animator.SetBool(IsPressed, _isPressed);
            }
        }
    }
}
