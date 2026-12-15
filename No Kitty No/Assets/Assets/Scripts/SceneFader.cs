using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Scripts
{
    public class SceneFader : MonoBehaviour
    {
        public Image fadeImage;
        public float fadeDuration = 1f;
        //public bool allowClickToFade = true;

        private bool _canClick;
        private bool _isFading;

        private string _sceneToLoad = null;

        void Start()
        {
            fadeImage.color = new Color(0, 0, 0, 0);

            if (SceneManager.GetActiveScene().buildIndex == 0)
            {
                Invoke(nameof(EnableClick), 3f);
            }
        }

        void EnableClick()
        {
            _canClick = true;
        }

        void Update()
        {
            if (!_canClick || _isFading) return;

            if (Input.GetMouseButtonDown(0))
            {
                FadeToScene(SceneManager.GetActiveScene().buildIndex + 1); 
            }
        }
    
        public void FadeToScene(string sceneName)
        {
            if (_isFading) return;
            _sceneToLoad = sceneName;
            StartCoroutine(FadeOutAndLoad());
        }
    
        public void FadeToScene(int buildIndex)
        {
            if (_isFading) return;
            _sceneToLoad = SceneUtility.GetScenePathByBuildIndex(buildIndex);
            StartCoroutine(FadeOutAndLoad());
        }

        private System.Collections.IEnumerator FadeOutAndLoad()
        {
            _isFading = true;

            float t = 0f;
            Color color = fadeImage.color;

            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Clamp01(t / fadeDuration);
                fadeImage.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }

            if (!string.IsNullOrEmpty(_sceneToLoad))
            {
                SceneManager.LoadScene(_sceneToLoad);
            }
        }
    }
}