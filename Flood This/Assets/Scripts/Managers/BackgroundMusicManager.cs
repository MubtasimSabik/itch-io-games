using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class BackgroundMusicManager : MonoBehaviour
    {
        public AudioClip backgroundMusic;

        private AudioSource _audioSource;
        private static BackgroundMusicManager _instance;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            _audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _audioSource.clip = backgroundMusic;
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = 0.5f;
            _audioSource.Play();

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Main")
            {
                _audioSource.Pause(); // Pause instead of destroy
            }
            else if (!_audioSource.isPlaying)
            {
                _audioSource.Play();
            }
        }
    }
}