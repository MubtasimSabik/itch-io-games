using Switches;
using UnityEngine;

namespace Environmental
{
    public class GateControllerLaser : MonoBehaviour

    {
        
        public AudioClip gateAudioClip; 
        private AudioSource _gateAudio;
        private bool _gateAudioPlayed;
        
        public GameObject grill; //
        public LaserReceiver laserReceiver; 

        void Start()
        {
            _gateAudio = transform.Find("Gate_Audio").GetComponent<AudioSource>();
            grill.SetActive(true);
            _gateAudioPlayed = false;
        }

        void Update()
        {
            if (laserReceiver != null)
            {
                if (laserReceiver.isActivated)
                {
                    if (!_gateAudioPlayed)
                    {
                        _gateAudio.PlayOneShot(gateAudioClip);
                        _gateAudioPlayed = true;
                    }
                    OpenGate();
                }
                // else
                // {
                //     _gateAudio.PlayOneShot(gateAudioClip);
                //     CloseGate();
                // }
            }
        }
    
        private void OpenGate()
        {
            //_gateAudio.PlayOneShot(gateAudioClip);
            grill.SetActive(false);
            //Debug.Log("Gate is now open!");
        }
    
        // private void CloseGate()
        // {
        //     //_gateAudio.PlayOneShot(gateAudioClip);
        //     grill.SetActive(true);
        //     //Debug.Log("Gate is now closed!");
        // }
    }
}