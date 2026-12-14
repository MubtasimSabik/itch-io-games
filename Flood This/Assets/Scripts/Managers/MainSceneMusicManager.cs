using System.Collections;
using Mechanics;
using UnityEngine;

namespace Managers
{
    public class MainSceneMusicManager : MonoBehaviour
    {
        public AudioClip calmClip;
        public AudioClip midClip;
        public AudioClip dangerClip;

        public Transform midThreshold;
        public Transform dangerThreshold;

        public PuddleSpawner puddleSpawner;

        private AudioSource _audioSource;
        private Coroutine _fadeRoutine;
        private AudioClip _currentClip;

        [SerializeField] private float fadeDuration = 0.5f;

        void Start()
        {
            _audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = 0.5f;

            _currentClip = calmClip;
            _audioSource.clip = _currentClip;
            _audioSource.Play();
        }

        void Update()
        {
            if (puddleSpawner == null || puddleSpawner.CurrentContactPoint == null) return;

            float contactY = puddleSpawner.CurrentContactPoint.position.y;
            AudioClip targetClip =
                contactY >= dangerThreshold.position.y ? dangerClip :
                contactY >= midThreshold.position.y    ? midClip :
                                                          calmClip;

            if (targetClip != _currentClip)
            {
                _currentClip = targetClip;
                if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
                _fadeRoutine = StartCoroutine(FadeToClip(_currentClip));
            }
        }

        private IEnumerator FadeToClip(AudioClip newClip)
        {
            // Fade out
            float startVol = _audioSource.volume;
            for (float t = 0; t < fadeDuration; t += Time.deltaTime)
            {
                _audioSource.volume = Mathf.Lerp(startVol, 0f, t / fadeDuration);
                yield return null;
            }
            _audioSource.volume = 0f;

            // Switch clip
            _audioSource.clip = newClip;
            _audioSource.Play();

            // Fade in
            for (float t = 0; t < fadeDuration; t += Time.deltaTime)
            {
                _audioSource.volume = Mathf.Lerp(0f, startVol, t / fadeDuration);
                yield return null;
            }
            _audioSource.volume = startVol;
        }
    }
}
