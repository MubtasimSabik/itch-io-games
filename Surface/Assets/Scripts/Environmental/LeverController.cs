using System.Collections;
using Player;
using UnityEngine;

namespace Environmental
{
    /// <summary>One-shot lever that starts two bridges alternating: one opens while the other closes, every 4 seconds.</summary>
    public class LeverController : LeverBase
    {
        const float AlternateInterval = 4f;

        public AudioClip leverAudioClip;
        public GameObject ePrompt;

        [Header("Bridge Controllers")]
        public BridgeController bridgeController1;
        public BridgeController bridgeController2;

        private AudioSource _leverAudio;
        private bool _isOn;

        protected override bool CanInteract => !_isOn;

        protected override void Start()
        {
            base.Start();
            if (ePrompt != null) ePrompt.SetActive(false);
            _leverAudio = FindAudio("Lever_Audio");
        }

        protected override void OnPlayerNearbyChanged(bool nearby)
        {
            if (ePrompt != null) ePrompt.SetActive(nearby);
        }

        protected override void OnHoldComplete()
        {
            _isOn = true;
            SetLeverState(true);
            if (_leverAudio != null) _leverAudio.PlayOneShot(leverAudioClip);
            PlayerVariables.IsBarrierPlanning = true; // the player's "pull" animation
            if (ePrompt != null) ePrompt.SetActive(false);
            if (bridgeController1 != null && bridgeController2 != null) StartCoroutine(AlternateBridges());
        }

        private IEnumerator AlternateBridges()
        {
            while (true)
            {
                bridgeController1.SetLeverActivated(true);
                bridgeController2.SetLeverActivated(false);
                yield return new WaitForSeconds(AlternateInterval);
                bridgeController1.SetLeverActivated(false);
                bridgeController2.SetLeverActivated(true);
                yield return new WaitForSeconds(AlternateInterval);
            }
            // ReSharper disable once IteratorNeverReturns
        }
    }
}
