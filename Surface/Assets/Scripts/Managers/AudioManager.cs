using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    /// <summary>
    /// Plays the background music, carried across scenes. When a scene loads it switches to that scene's
    /// LevelSettings.music; a scene with no track set (or no LevelSettings) keeps the current one playing.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;

        [Header("Audio Source")]
        [SerializeField] AudioSource backgroundMusic;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // The AudioManager is created in the first scene, after that scene's sceneLoaded has fired.
        private void Start() => PlayMusic(LevelSettings.Current);

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayMusic(LevelSettings.Current);

        private void PlayMusic(LevelSettings settings)
        {
            if (settings == null || settings.music == null || backgroundMusic == null) return;
            if (backgroundMusic.clip == settings.music && backgroundMusic.isPlaying) return;

            backgroundMusic.clip = settings.music;
            backgroundMusic.loop = true;
            backgroundMusic.Play();
        }
    }
}
