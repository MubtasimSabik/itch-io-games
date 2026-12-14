using UnityEngine;

namespace Switches
{
    public class LaserReceiver : MonoBehaviour
    {

        public AudioClip receiverAudioClip;
        
        [SerializeField] private AudioSource _receiverAudio;
        
        public bool isActivated;

        public void Start()
        {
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