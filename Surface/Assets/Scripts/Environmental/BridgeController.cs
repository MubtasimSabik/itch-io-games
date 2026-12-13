using System.Collections;
using UnityEngine;

namespace Environmental
{
    public class BridgeController : MonoBehaviour
    {
        public AudioClip drawBridgeAudioClip; 
        private AudioSource _drawBridgeAudio;
        
        public GameObject bridgeClosed; // Closed bridge object
        public GameObject bridgeOpened; // Opened bridge object
        private Animator _animator; // Animator reference

        private bool _leverActivated; // Tracks if the lever is active
        private bool _isWorking; // Ensures only one coroutine runs

        private static readonly int OpenTrigger = Animator.StringToHash("OpenBridge");
        private static readonly int CloseTrigger = Animator.StringToHash("CloseBridge");

        void Start()
        {
            _drawBridgeAudio = transform.Find("DrawBridge_Audio").GetComponent<AudioSource>();
            _animator = GetComponent<Animator>();
            SetBridgeState(false); // Start in closed state
        }

        public void SetLeverActivated(bool isActivated)
        {
            if (isActivated == _leverActivated) return; // Ignore duplicate calls
            
            _leverActivated = isActivated;

            if (_leverActivated)
            {
                if (!_isWorking)
                {
                    _isWorking = true;
                    StartCoroutine(BridgeCycle());
                }
            }
            else
            {
                StartCoroutine(StopBridgeAfterClosing());
            }
        }

        private IEnumerator BridgeCycle()
        {
            while (_leverActivated)
            {
                //Debug.Log("Opening Bridge...");
                _animator.SetTrigger(OpenTrigger);
                _drawBridgeAudio.PlayOneShot(drawBridgeAudioClip);

                SetBridgeState(true);

                yield return new WaitForSeconds(4f); // Keep it open

                //Debug.Log("Closing Bridge...");
                //_animator.SetTrigger(CloseTrigger);
                SetBridgeState(false);

                yield return new WaitForSeconds(4f); // Keep it closed
            }

            _isWorking = false;
        }

        private IEnumerator StopBridgeAfterClosing()
        {
            //Debug.Log("Stopping bridge, ensuring closing animation plays...");
            
            _animator.SetTrigger(CloseTrigger); 
            SetBridgeState(false);

            yield return new WaitForSeconds(1.5f);
            
            //Debug.Log("Bridge has stopped.");
            _isWorking = false;
            _animator.Play("IdleClosed"); 
        }

        private void SetBridgeState(bool isOpen)
        {
            if (bridgeClosed) bridgeClosed.SetActive(!isOpen);
            if (bridgeOpened) bridgeOpened.SetActive(isOpen);
        }
    }
}
