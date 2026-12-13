using UnityEngine;
using System.Collections;

namespace Environmental
{
    public class BridgeControllerNonPero : MonoBehaviour
    {
        
        public AudioClip drawBridgeAudioClip; 
        private AudioSource _drawBridgeAudio;
        
        public GameObject bridgeClosed; // Closed bridge object (with animation)
        public GameObject bridgeOpened; // Opened bridge object (static)

        private Animator _animator;
        private bool _isOpen; // Start in closed state
        private static readonly int OpenBridge = Animator.StringToHash("OpenBridge");

        //private static readonly int OpenBridge = Animator.StringToHash("OpenBridge");

        void Start()
        {
            _animator = GetComponent<Animator>();
            _drawBridgeAudio = transform.Find("DrawBridge_Audio").GetComponent<AudioSource>();

            _isOpen = false;
            SetBridgeState(_isOpen); // Ensure it starts in closed state
        }

        public void SetLeverActivated()
        {
            if (_isOpen) return; 
            
            _isOpen = true;

            if (bridgeClosed != null)
            {
                if (_animator != null)
                {
                    _animator.SetTrigger(OpenBridge); // Play opening animation
                    //_animator.Play("Opening");
                    StartCoroutine(WaitForBridgeAnimation(_animator)); // Wait before swapping prefabs
                }
                else
                {
                    SetBridgeState(true); // Instantly switch if no animation
                }
            }
            else
            {
                //Debug.LogError("BridgeClosed object is missing!");
            }
        }

        private IEnumerator WaitForBridgeAnimation(Animator animator)
        {
            _drawBridgeAudio.PlayOneShot(drawBridgeAudioClip);

            // Wait for "Opening" to actually start
            while (!animator.GetCurrentAnimatorStateInfo(0).IsName("Opening"))
                yield return null;

            // Now wait for the full animation to play
            float duration = animator.GetCurrentAnimatorStateInfo(0).length;
            yield return new WaitForSeconds(duration);

            SetBridgeState(true); // Now switch the visual state
        }


        private void SetBridgeState(bool isOpen)
        {
            if (bridgeClosed != null) bridgeClosed.SetActive(!isOpen);
            if (bridgeOpened != null) bridgeOpened.SetActive(isOpen);
        }
        
    }
}

