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
            string sceneName = scene.name;

            // Skip UI for Main Menu, Prologue, and Epilogue
            if (scene.buildIndex == 0 || sceneName == "0. Prologue" || sceneName == "6. Epilogue")
                return;

            if (FindFirstObjectByType<BarrierUIManager>() == null)
            {
                GameObject newUI = Instantiate(barrierUIPrefab);
                newUI.SetActive(true);
            }

            StartCoroutine(InitializeBarrierUI());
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

        private IEnumerator InitializeBarrierUI()
        {
            yield return new WaitForSeconds(0.2f);

            string sceneName = SceneManager.GetActiveScene().name;

            if (sceneName == "0. Prologue" || sceneName == "6. Epilogue")
                yield break;

            var barrierUIManager = FindFirstObjectByType<BarrierUIManager>();
            if (barrierUIManager == null) yield break;

            switch (sceneName)
            {
                case "1. Level 0":
                    barrierUIManager.SetBarrierLimits(4, 3, 2);
                    break;
                case "2. Level 1":
                    barrierUIManager.SetBarrierLimits(3, 2, 0);
                    break;
                case "3. Level 2":
                    barrierUIManager.SetBarrierLimits(1, 0, 4);
                    break;
                case "4. Level 3":
                    barrierUIManager.SetBarrierLimits(0, 1, 3);
                    break;
                case "5. Level 4":
                    barrierUIManager.SetBarrierLimits(0, 4, 1);
                    break;
            }
        }
    }
}
