using Managers;
using Player;
using UnityEngine;

namespace Switches
{
    public class TrickLever1 : MonoBehaviour
    {
        public AudioClip leverAudioClip; 
        private AudioSource _leverAudio;
        
        [Header("Lever Components")] public GameObject leverOff; // Reference to the "off" lever child object
        public GameObject leverOn; // Reference to the "on" lever child object
        public GameObject showSpinner; // Reference to the hold spinner UI element

        public GameObject barrier;

        [Header("Lever Settings")] public float holdDuration = 1f; // Time required to hold E to toggle the lever

        private bool _isOn; // Tracks whether the lever is in the "on" state
        private float _holdTimer; // Tracks how long E has been held
        private bool _isNearLever; // Tracks if the player is near the lever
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
            // Ensure the lever starts in the "off" state
            SetLeverState(false);
        }

        private void HandleLeverInteraction()
        {
            if (!_isNearLever || _isOn) return;

            if (GameInput.Player.Action.IsPressed())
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
            _isOn = !_isOn; //flipped
            SetLeverState(_isOn);
            _leverAudio.PlayOneShot(leverAudioClip);

            if (_isOn)
            {
                Destroy(barrier);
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

