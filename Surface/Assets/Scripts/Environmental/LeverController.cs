using Player;
using UnityEngine;
using System.Collections;

namespace Environmental
{
    public class LeverController : MonoBehaviour
    {
        public AudioClip leverAudioClip; 
        private AudioSource _leverAudio;
        
        [Header("Lever Components")]
        public GameObject leverOff;       // Reference to the "off" lever child object
        public GameObject leverOn;        // Reference to the "on" lever child object
        public GameObject ePrompt;        // Reference to the "E" prompt UI element
        public GameObject showSpinner;    // Reference to the hold spinner UI element

        [Header("Bridge Controllers")]
        public BridgeController bridgeController1; // First bridge
        public BridgeController bridgeController2; // Second bridge

        [Header("Lever Settings")]
        public float holdDuration = 1f; // Time required to hold E to toggle the lever
        private bool _isOn;             // Tracks whether the lever is in the "on" state
        private float _holdTimer;       // Tracks how long E has been held
        private bool _isNearLever;      // Tracks if the player is near the lever
        private bool _isMechanismRunning;
        
        void Start()
        {
            InitializeLever();
            _leverAudio = transform.Find("Lever_Audio").GetComponent<AudioSource>();
        }

        void Update()
        {
            HandleLeverInteraction();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isNearLever = true;
                ShowEPrompt(true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isNearLever = false;
                ShowEPrompt(false);
                ResetHoldTimer();
            }
        }

        private void InitializeLever()
        {
            // Ensure the lever starts in the "off" state
            SetLeverState(false);

            // Hide the "E" prompt at the start
            if (ePrompt != null) ePrompt.SetActive(false);

            // Check if BridgeControllers are assigned
            if (bridgeController1 == null && bridgeController2 == null)
            {
                //Debug.LogWarning("No BridgeControllers are assigned to the LeverController!");
            }
        }

        private void HandleLeverInteraction()
        {
            if (!_isNearLever || _isOn) return; // Prevent interaction if already on

            if (Input.GetKey(KeyCode.E))
            {
                ShowSpinner(true);
                _holdTimer += Time.deltaTime;

                if (_holdTimer >= holdDuration)
                {
                    ToggleLever();
                    PlayerVariables.IsBarrierPlanning = true;
                    ResetHoldTimer();
                }
            }
            else
            {
                ResetHoldTimer();
            }
        }

        private void ToggleLever()
        {
            _isOn = !_isOn;
            SetLeverState(_isOn);
            _leverAudio.PlayOneShot(leverAudioClip);
            
            if (_isOn)
            {
                if (!_isMechanismRunning)
                {
                    _isMechanismRunning = true;
                    StartCoroutine(AlternateBridges());
                }
            }
            else
            {
                _isMechanismRunning = false;
                StopAllCoroutines();

                if (bridgeController1 && bridgeController2)
                {
                    // Ensure both bridges are closed when stopping
                    bridgeController1.SetLeverActivated(false);
                    bridgeController2.SetLeverActivated(false);
                }
            }
        }

        private IEnumerator AlternateBridges()
        {
            //bool isBridge1Open = true; 

            while (_isMechanismRunning)
            {
                bridgeController1.SetLeverActivated(true);
                bridgeController2.SetLeverActivated(false);
                yield return new WaitForSeconds(4f);
                bridgeController1.SetLeverActivated(false);
                bridgeController2.SetLeverActivated(true);
                yield return new WaitForSeconds(4f);
            }
            
        }

        private void SetLeverState(bool isOn)
        {
            if (leverOff) leverOff.SetActive(!isOn);
            if (leverOn) leverOn.SetActive(isOn);
        }

        private void ShowEPrompt(bool show)
        {
            if (ePrompt != null) ePrompt.SetActive(show);
        }

        private void ShowSpinner(bool show)
        {
            if (showSpinner != null) showSpinner.SetActive(show);
        }

        private void ResetHoldTimer()
        {
            ShowSpinner(false);
            _holdTimer = 0f;
        }
    }
}
