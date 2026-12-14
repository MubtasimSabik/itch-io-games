using Environmental;
using Player;
using UnityEngine;

namespace Switches
{
    /// <summary>One-shot lever that removes a barrier.</summary>
    public class TrickLever1 : LeverBase
    {
        public AudioClip leverAudioClip;
        public GameObject barrier;

        private AudioSource _leverAudio;
        private bool _isOn;

        protected override bool CanInteract => !_isOn;

        protected override void Start()
        {
            base.Start();
            _leverAudio = FindAudio("Lever_Audio");
        }

        protected override void OnHoldComplete()
        {
            _isOn = true;
            SetLeverState(true);
            if (_leverAudio != null) _leverAudio.PlayOneShot(leverAudioClip);
            PlayerVariables.IsBarrierPlanning = true; // the player's "pull" animation
            if (barrier != null) Destroy(barrier);
        }
    }
}
