using Switches;
using UnityEngine;

namespace Environmental
{
    /// <summary>A door that opens (disappears) once its laser receiver has been powered, with the door sound.</summary>
    public class LaserDoor : MonoBehaviour
    {
        public LaserReceiver laserReceiver;
        [Tooltip("The door object that is switched off when the receiver is powered.")]
        public GameObject laserDoor;

        public AudioClip doorClip;
        [SerializeField] private AudioSource _doorAudio;

        private void Update()
        {
            if (laserReceiver == null || !laserReceiver.isActivated) return;

            laserDoor.SetActive(false);
            if (_doorAudio != null && doorClip != null) _doorAudio.PlayOneShot(doorClip);
            enabled = false; // open for good: stop checking
        }
    }
}
