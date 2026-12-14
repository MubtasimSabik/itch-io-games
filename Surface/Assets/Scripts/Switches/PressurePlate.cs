using Environmental;
using UnityEngine;

namespace Switches
{
    /// <summary>Plate that holds a gate open while something stands on it.</summary>
    public class PressurePlate : PressurePlateBase
    {
        public GateController gate;
        public AudioClip gateClip;

        private AudioSource _gateAudio;

        protected override void Start()
        {
            base.Start();
            _gateAudio = FindAudio("Gate_Audio");
        }

        protected override void OnPressed() => SetGate(true);
        protected override void OnReleased() => SetGate(false);

        private void SetGate(bool open)
        {
            if (gate == null) return;
            if (open) gate.OpenGate();
            else gate.CloseGate();
            if (_gateAudio != null) _gateAudio.PlayOneShot(gateClip);
        }
    }
}
