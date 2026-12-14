using UnityEngine;

namespace Environmental
{
    /// <summary>Lever that flips a trick bridge each time it is pulled (the bridge starts open; pulling closes it).</summary>
    public class LeverControllerBridge : LeverBase
    {
        public AudioClip platformAudioClip;

        [Header("Bridge Controller")]
        public TrickBridgeController bridgeController;

        private AudioSource _platformAudio;
        private bool _isOn;

        protected override void Start()
        {
            base.Start();
            _platformAudio = FindAudio("Platform_Audio");
        }

        protected override void OnHoldComplete()
        {
            _isOn = !_isOn;
            SetLeverState(_isOn);
            if (_platformAudio != null) _platformAudio.PlayOneShot(platformAudioClip);
            if (bridgeController != null) bridgeController.SetLeverActivated(!_isOn);
        }
    }
}
