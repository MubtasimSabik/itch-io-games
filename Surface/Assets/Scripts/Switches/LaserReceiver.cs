using UnityEngine;

namespace Switches
{
    public class LaserReceiver : MonoBehaviour
    {

        public AudioClip receiverAudioClip;
        
        private AudioSource _receiverAudio;
        
        public bool isActivated;

        public void Start()
        {
            _receiverAudio = transform.Find("Receiver_Audio").GetComponent<AudioSource>();
        }
        
        public void Activate()
        {
            if (isActivated) return;
            isActivated = true;
            _receiverAudio.PlayOneShot(receiverAudioClip);
            //Debug.Log("Laser Receiver Activated!");
        }
        
    }
}