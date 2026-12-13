using Environmental;
using UnityEngine;

namespace Switches
{
    public class PressurePlateBridgeNonPero : MonoBehaviour
    {
        public BridgeControllerNonPero bridgeController;
        private Animator _animator;
        private bool _isPressed;

        private static readonly int IsPressed = Animator.StringToHash("isPressed");

        void Start()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isPressed && (other.CompareTag("Player") || other.CompareTag("Enemy")))
            {
                _isPressed = true;
                bridgeController.SetLeverActivated();
                UpdateAnimatorState();
                //Debug.Log("Pressure pad activated, opening bridge.");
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