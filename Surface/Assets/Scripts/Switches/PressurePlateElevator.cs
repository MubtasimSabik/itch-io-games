using Environmental;
using UnityEngine;

namespace Switches
{
    public class PressurePad : MonoBehaviour
    {
        private Animator _animator; // Reference to the Animator component
        public Elevator elevator; // Reference to the Elevator script
        private bool _isPressed; // Tracks the toggle state
        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        private void Start()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                ToggleState();
            }
        }

        private void ToggleState()
        {
            _isPressed = !_isPressed; // Toggle the state (true becomes false and vice versa)
            UpdateAnimatorState();

            if (_isPressed)
            {
                elevator.StartElevatorCycle(); // Activate on press
            }
            else
            {
                elevator.StopElevatorCycle(); // Deactivate on second press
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