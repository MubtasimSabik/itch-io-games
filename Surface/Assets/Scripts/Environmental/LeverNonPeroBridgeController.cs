using UnityEngine;

namespace Environmental
{
    /// <summary>One-shot lever that lowers a drawbridge and switches off two lasers.</summary>
    public class LeverNonPeroBridgeController : LeverBase
    {
        [Header("Audio")]
        public AudioClip bridgeAudioClip;

        [Header("Bridge Controller")]
        public DrawBridgeControllerNonPero2 bridgeController;

        [Header("Laser Objects to Disable")]
        public GameObject laser1;
        public GameObject laser2;

        private AudioSource _bridgeAudio;
        private bool _isActivated;

        protected override bool CanInteract => !_isActivated;

        protected override void Start()
        {
            base.Start();
            _bridgeAudio = FindAudio("Bridge_Audio");
        }

        protected override void OnHoldComplete()
        {
            _isActivated = true;
            SetLeverState(true);
            if (_bridgeAudio != null) _bridgeAudio.PlayOneShot(bridgeAudioClip);
            if (bridgeController != null) bridgeController.ActivateBridge();
            if (laser1 != null) laser1.SetActive(false);
            if (laser2 != null) laser2.SetActive(false);
        }
    }
}
