using Environmental;
using UnityEngine;

namespace Switches
{
    public class PressurePlateBridge : MonoBehaviour
    {
        public BridgeController bridgeController; // Reference to the BridgeController
        private Animator _animator;
        private bool _isPressed; // Tracks the current plate state
        private bool _bridgeIsOpen; // Tracks if the bridge is open

        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = true;
                ToggleBridge(); // Toggle bridge state
                UpdateAnimatorState();
                //Debug.Log("Pressure plate activated.");
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.CompareTag("Enemy"))
            {
                _isPressed = false;
                UpdateAnimatorState();
                //Debug.Log("Pressure plate deactivated.");
            }
        }

        private void ToggleBridge()
        {
            if (bridgeController)
            {
                _bridgeIsOpen = !_bridgeIsOpen; // Flip the state
                bridgeController.SetLeverActivated(_bridgeIsOpen);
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