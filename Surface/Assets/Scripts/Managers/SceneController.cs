using System.Collections;
using Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class SceneController : MonoBehaviour
    {
        public static SceneController Instance;
        public GameObject barrierUIPrefab;

        private void Awake()
        {
          
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                SceneManager.sceneLoaded += OnSceneLoaded;
                //Debug.Log("SceneController initialized and marked DontDestroyOnLoad.");
            }
            else
            {
                //Debug.LogWarning("Duplicate SceneController found, destroying this one.");
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            //Debug.LogWarning("SceneController was destroyed! This will break scene transitions.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var settings = LevelSettings.Current;
            if (settings == null || !settings.usesBarriers) return;

            if (FindFirstObjectByType<BarrierUIManager>() == null)
            {
                GameObject newUI = Instantiate(barrierUIPrefab);
                newUI.SetActive(true);
            }

            StartCoroutine(InitializeBarrierUI(settings));
        }


        public void NextLevel()
        {
            //Debug.Log($"Attempting to load next scene: {SceneManager.GetActiveScene().buildIndex + 1}");

            if (Instance == null)
            {
                //Debug.LogError("SceneController.Instance is missing! Cannot load the next level.");
                return;
            }

            int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;

            if (nextSceneIndex >= SceneManager.sceneCountInBuildSettings)
            {
               // Debug.LogError( "No more levels to load.");
                return;
            }

            SceneManager.LoadScene(nextSceneIndex);
        }

        // Waits a moment so the barrier UI has set itself up before the counts arrive.
        private IEnumerator InitializeBarrierUI(LevelSettings settings)
        {
            yield return new WaitForSeconds(0.2f);
            var barrierUIManager = FindFirstObjectByType<BarrierUIManager>();
            if (barrierUIManager == null || settings == null) yield break;
            barrierUIManager.SetBarrierLimits(settings.basicBarriers, settings.bounceBarriers, settings.reflectBarriers);
        }
    }
}
