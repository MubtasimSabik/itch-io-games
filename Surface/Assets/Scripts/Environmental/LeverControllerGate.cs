using UnityEngine;

namespace Environmental
{
    /// <summary>Lever that opens and closes a gate each time it is pulled.</summary>
    public class LeverControllerGate : LeverBase
    {
        public AudioClip gateAudioClip;

        [Header("Gate Controller")]
        public GateController gateController;

        private AudioSource _gateAudio;
        private bool _isOn;

        protected override void Start()
        {
            base.Start();
            _gateAudio = FindAudio("Gate_Audio");
        }

        protected override void OnHoldComplete()
        {
            _isOn = !_isOn;
            SetLeverState(_isOn);
            if (_gateAudio != null) _gateAudio.PlayOneShot(gateAudioClip);
            if (gateController == null) return;
            if (_isOn) gateController.OpenGate();
            else gateController.CloseGate();
        }
    }
}
