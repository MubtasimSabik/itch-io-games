using UnityEngine;
using System.Collections;

namespace Environmental
{
    public class DrawBridgeControllerNonPero2 : MonoBehaviour
    {
        [Header("Bridge Objects")]
        public GameObject bridgeClosed; // Closed bridge object (child with sprite)
        public GameObject bridgeOpened; // Opened bridge object (child with sprite)

        private Animator _animator; 
        private bool _isActivated; // Ensures bridge only opens once
        private static readonly int OpenBridge = Animator.StringToHash("OpenBridge");

        void Start()
        {
            // Ensure correct initial state (bridge starts closed)
            if (bridgeClosed != null) bridgeClosed.SetActive(true);
            if (bridgeOpened != null) bridgeOpened.SetActive(false);

            // Get animator from parent object (where script is attached)
            _animator = GetComponent<Animator>();

            if (_animator == null)
            {
                Debug.LogError("No Animator found on parent object!");
            }
        }

        public void ActivateBridge()
        {
            if (_isActivated) return; // Prevent multiple activations

            _isActivated = true;
            //Debug.Log("Bridge activation started.");

            if (_animator != null)
            {
                bridgeClosed.SetActive(true); // Ensure it's active for animation
                _animator.ResetTrigger(OpenBridge); // Clear any previous triggers
                _animator.SetTrigger(OpenBridge); // Trigger animation

                //Debug.Log("OpenBridge animation triggered.");
                StartCoroutine(WaitForAnimationToEnd());
            }
            else
            {
                //Debug.LogWarning("No Animator found! Instantly switching.");
                SwitchBridgeState();
            }
        }

        private IEnumerator WaitForAnimationToEnd()
        {
            if (_animator != null)
            {
                //Debug.Log("Waiting for opening animation...");
                
                // Wait until animation state switches to "Opening"
                while (!_animator.GetCurrentAnimatorStateInfo(0).IsName("Opening"))
                {
                    yield return null; // Wait until the animation starts playing
                }

                // Get the actual animation duration
                float animationTime = _animator.GetCurrentAnimatorStateInfo(0).length;
                //Debug.Log($"Animation Length: {animationTime} seconds");

                yield return new WaitForSeconds(animationTime); // Wait for animation to finish
            }
            else
            {
                yield return new WaitForSeconds(1.5f); // Default delay if no animator
            }

            SwitchBridgeState();  // Switch to opened state
        }

        private void SwitchBridgeState()
        {
            //Debug.Log("Switching bridge to opened state.");
            if (bridgeClosed != null) bridgeClosed.SetActive(false);
            if (bridgeOpened != null) bridgeOpened.SetActive(true);
        }
    }
}
