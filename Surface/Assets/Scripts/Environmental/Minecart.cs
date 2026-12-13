using System.Collections;
using UnityEngine;

namespace Environmental
{
    public class Minecart : MonoBehaviour
    {
        public AudioClip minecartAudioClip;
        
        private AudioSource _minecartAudio;
    
        private Coroutine _loopCoroutine;

    
        void Start()
        {
            _minecartAudio = transform.Find("Cart_Audio").GetComponent<AudioSource>();
            _loopCoroutine = StartCoroutine(LoopMinecartSound());
        }

        private IEnumerator LoopMinecartSound()
        {
            while (true)
            {
                _minecartAudio.PlayOneShot(minecartAudioClip);
                yield return new WaitForSeconds(1.7f);
            }
            // ReSharper disable once IteratorNeverReturns
        }
    }
}
