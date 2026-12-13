using UnityEngine;

namespace Environmental
{
    public class LeverNonPeroBridgeController : MonoBehaviour
    {
        [Header("Audio")]
        public AudioClip bridgeAudioClip;
        private AudioSource _bridgeAudio;
        
        [Header("Lever Components")]
        public GameObject leverOff;
        public GameObject leverOn;
        public GameObject showSpinner;

        [Header("Bridge Controller")]
        public DrawBridgeControllerNonPero2 bridgeController;

        [Header("Laser Objects to Disable")]
        public GameObject laser1;
        public GameObject laser2;

        [Header("Lever Settings")]
        public float holdDuration = 1f;

        private bool _isActivated; 
        private float _holdTimer;
        private bool _isNearLever;

        void Start()
        {
            InitializeLever();
            _bridgeAudio = transform.Find("Bridge_Audio").GetComponent<AudioSource>();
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
                //Debug.LogWarning("BridgeController is not assigned to the Lever!");
            }
        }

        private void HandleLeverInteraction()
        {
            if (!_isNearLever || _isActivated) return; // Lever already used, do nothing

            if (Input.GetKey(KeyCode.E))
            {
                ShowSpinner(true);
                _holdTimer += Time.deltaTime;

                if (_holdTimer >= holdDuration)
                {
                    ActivateLever();
                    ResetHoldTimer();
                }
            }
            else
            {
                ResetHoldTimer();
            }
        }

        private void ActivateLever()
        {
            _isActivated = true; // Lever can only be activated once
            SetLeverState(true);

            _bridgeAudio.PlayOneShot(bridgeAudioClip);
            
            if (bridgeController != null)
            {
                bridgeController.ActivateBridge(); // Open the bridge
            }

            DisableLasers(); //  Disable both laser objects
        }

        private void DisableLasers()
        {
            if (laser1 != null) 
            {
                laser1.SetActive(false);
                //Debug.Log(" Laser 1 Disabled!");
            }

            if (laser2 != null) 
            {
                laser2.SetActive(false);
                //Debug.Log(" Laser 2 Disabled!");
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
