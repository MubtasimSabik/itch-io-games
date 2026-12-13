using UnityEngine;

namespace Environmental
{
    public class LeverControllerBridge : MonoBehaviour
    {
        public AudioClip platformAudioClip; 
        private AudioSource _platformAudio;
        
        [Header("Lever Components")]
        public GameObject leverOff;
        public GameObject leverOn;
        public GameObject showSpinner;

        [Header("Bridge Controller")]
        public TrickBridgeController bridgeController;

        [Header("Lever Settings")]
        public float holdDuration = 1f;

        private bool _isOn; // Tracks the lever state
        private float _holdTimer;
        private bool _isNearLever;
        private bool _bridgeIsOpen; // Tracks the bridge state

        void Start()
        {
            InitializeLever();
            _platformAudio = transform.Find("Platform_Audio").GetComponent<AudioSource>();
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
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isNearLever = false;
                ResetHoldTimer();
            }
        }

        private void InitializeLever()
        {
            SetLeverState(false);
            
            if (bridgeController == null)
            {
                //Debug.LogWarning("BridgeController is not assigned to the LeverControllerBridge!");
            }
        }

        private void HandleLeverInteraction()
        {
            if (!_isNearLever) return;

            if (Input.GetKey(KeyCode.E))
            {
                ShowSpinner(true);
                _holdTimer += Time.deltaTime;

                if (_holdTimer >= holdDuration)
                {
                    ToggleLever();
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
            _platformAudio.PlayOneShot(platformAudioClip);

            if (bridgeController != null)
            {
                bridgeController.SetLeverActivated(!_isOn); // Invert lever state for the bridge
            }
        }


        private void SetLeverState(bool isOn)
        {
            if (leverOff) leverOff.SetActive(!isOn);
            if (leverOn) leverOn.SetActive(isOn);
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
