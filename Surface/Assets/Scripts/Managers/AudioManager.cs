using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;

        private string _currentScene;

        [Header("Audio Source")]
        [SerializeField] AudioSource backgroundMusic;

        [Header("Music Tracks")]
        public AudioClip mainMenuTheme;
        public AudioClip prologueTheme;
        public AudioClip theme1;
        public AudioClip theme2;
        public AudioClip theme3;
        public AudioClip epilogueTheme;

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
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayMusicForScene(scene.name);
        }

        public void PlayMusicForScene(string sceneName)
        {
            if (sceneName == _currentScene) return;

            _currentScene = sceneName;
            AudioClip clip = GetMusicForScene(sceneName);

            if (clip != null && backgroundMusic != null && backgroundMusic.clip != clip)
            {
                backgroundMusic.clip = clip;
                backgroundMusic.loop = true;
                backgroundMusic.Play();
            }
            
            // if (ShouldPlayWind(sceneName))
            // {
            //     if (windSfx != null && wind != null)
            //     {
            //         windSfx.clip = wind;
            //         windSfx.loop = true;
            //         windSfx.Play();
            //     }
            // }
            // else
            // {
            //     if (windSfx != null)
            //     {
            //         windSfx.Stop();
            //     }
            // }
        }

        private AudioClip GetMusicForScene(string sceneName)
        {
            return sceneName switch
            {
                "MainMenu" => mainMenuTheme,
                "0. Prologue" => prologueTheme,
                "1. Level 0" => theme1,
                "2. Level 1" => theme1,
                "3. Level 2" => theme2,
                "4. Level 3" => theme2,
                "5. Level 4" => theme3,
                "6. Epilogue" => epilogueTheme,
                _ => mainMenuTheme,
            };
        }
        
        
         // private bool ShouldPlayWind(string sceneName)
         // {
         //     return sceneName is "1. Level 0" or "2. Level 1" or "3. Level 2" or "4. Level 3" or "5. Level 4";
         // }


         // (for settings)
         // public void SetMusicVolume(float volume)
         // {
         //     if (backgroundMusic != null)
         //         backgroundMusic.volume = volume;
         // }
         //
         // public void SetSfxVolume(float volume)
         // {
         //     if (windSfx != null)
         //         windSfx.volume = volume;
         // }

    }
}
