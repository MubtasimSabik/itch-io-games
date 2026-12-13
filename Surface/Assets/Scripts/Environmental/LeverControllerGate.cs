using UnityEngine;

namespace Environmental
{
    public class LeverControllerGate : MonoBehaviour
    {
        
        public AudioClip gateAudioClip;
        private AudioSource _gateAudio;
        
        [Header("Lever Components")]
        public GameObject leverOff;
        public GameObject leverOn;
        public GameObject showSpinner;

        [Header("Gate Controller")]
        public GateController gateController;

        [Header("Lever Settings")]
        public float holdDuration = 1f;

        private bool _isOn;
        private float _holdTimer;
        private bool _isNearLever;

        void Start()
        {
            InitializeLever();
            _gateAudio = transform.Find("Gate_Audio").GetComponent<AudioSource>();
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
           
            if (gateController == null)
            {
                //Debug.LogWarning("GateController is not assigned to the LeverControllerGate!");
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
            _gateAudio.PlayOneShot(gateAudioClip);

            if (gateController != null)
            {
                if (_isOn)
                    gateController.OpenGate();  // Turns off the grill
                else
                    gateController.CloseGate(); // Turns on the grill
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
