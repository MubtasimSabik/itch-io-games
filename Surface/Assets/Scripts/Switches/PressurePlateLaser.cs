using UnityEngine;

namespace Switches
{
    public class PressurePlateLaser : MonoBehaviour
    {
        private Animator _animator; // Reference to the Animator component
        private bool _isPressed; // Tracks if the pressure plate is pressed
        public LineRenderer laser; //Assign this in the Inspector

        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>(); // Get the Animator component
            
            if (laser != null)
            {
                laser.enabled = false; //Ensure Laser starts OFF
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = true;
                UpdateAnimatorState();
                ToggleLaser(true); //Turn ON the laser
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_isPressed)
            {
                UpdateAnimatorState();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = false;
                UpdateAnimatorState();
                ToggleLaser(false); // Turn OFF the laser
            }
        }

        private void UpdateAnimatorState()
        {
            _animator.SetBool(IsPressed, _isPressed);
        }

        private void ToggleLaser(bool state)
        {
            if (laser != null)
            {
                laser.enabled = state;
                //Debug.Log(state ? "Laser Activated!" : "Laser Deactivated!");
            }
        }
    }
}