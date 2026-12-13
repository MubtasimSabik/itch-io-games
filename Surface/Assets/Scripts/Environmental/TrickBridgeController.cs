using UnityEngine;

namespace Environmental
{
    public class TrickBridgeController : MonoBehaviour
    {
        public GameObject bridgeClosed; // Closed bridge object (child)
        public GameObject bridgeOpened; // Opened bridge object (child)
        private Animator _animator; // Animator is on the parent GameObject

        private bool _isOpen = true; // Bridge starts open

        private static readonly int OpenTrigger = Animator.StringToHash("OpenBridge");
        private static readonly int CloseTrigger = Animator.StringToHash("CloseBridge");

        void Start()
        {
            _animator = GetComponent<Animator>(); // Animator is on the parent

            if (_animator == null)
            {
                //Debug.LogError("Animator not found on parent GameObject!");
                return;
            }

            SetBridgeState(_isOpen); // Ensure the correct start state
        }

        public void SetLeverActivated(bool isActivated)
        {
            //if (isActivated == _isOpen) return; // Ignore if no state change
            
            _isOpen = isActivated;

            if (_isOpen)
            {
                _animator.SetTrigger(OpenTrigger);
                SetBridgeState(_isOpen);
            }
            else
            {
                _animator.SetTrigger(CloseTrigger);
                SetBridgeState(_isOpen);
            }
        }

       

        private void SetBridgeState(bool isOpen)
        {
            if (bridgeClosed != null) bridgeClosed.SetActive(!isOpen);
            if (bridgeOpened != null) bridgeOpened.SetActive(isOpen);
        }
    }
}
