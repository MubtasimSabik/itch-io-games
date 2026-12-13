using System.Collections;
using Switches;
using UnityEngine;

namespace Environmental
{
    public class LevelGateController1 : MonoBehaviour
    {
        public LaserReceiver laserReceiver;
        public AudioClip gateClip;
        private AudioSource _gateAudio;
        private bool _gateSoundPlayed;
        private bool _opening;


        private void Start()
        {
            _gateAudio = transform.Find("Door_Audio").GetComponent<AudioSource>();
            _gateSoundPlayed = false;
        }

        void Update()
        {
            // Start opening once; the receiver never switches back off.
            if (_opening || laserReceiver == null || !laserReceiver.isActivated) return;
            _opening = true;
            StartCoroutine(OpenGate(1f));
        }
    
        private IEnumerator OpenGate(float delay)
        {
            if (laserReceiver != null && laserReceiver.isActivated)
            {
                if (!_gateSoundPlayed)
                {
                    _gateAudio.PlayOneShot(gateClip);
                    _gateSoundPlayed = true;
                }
                yield return new WaitForSeconds(delay);
                gameObject.SetActive(false); // Correct way to disable collider
                //Debug.Log("Gate Opened: Collider Disabled!");
            }
        }
    }
}