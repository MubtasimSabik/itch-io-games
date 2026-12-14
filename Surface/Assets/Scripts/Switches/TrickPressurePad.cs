using UnityEngine;

namespace Switches
{
    /// <summary>One-shot trap plate: stepping on it makes a platform fall through (its collider switches off).</summary>
    public class TrickPressurePad : PressurePlateBase
    {
        public AudioClip platformAudioClip;
        public GameObject platform;

        private AudioSource _platformAudio;

        protected override bool OneShot => true;

        protected override void Start()
        {
            base.Start();
            _platformAudio = FindAudio("Platform_Audio");
        }

        protected override void OnPressed()
        {
            if (platform == null) return;
            if (_platformAudio != null) _platformAudio.PlayOneShot(platformAudioClip);
            if (platform.TryGetComponent(out BoxCollider2D platformCollider)) platformCollider.enabled = false;
        }
    }
}
