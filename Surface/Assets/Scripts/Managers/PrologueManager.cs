using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Managers
{
    public class PrologueManager : MonoBehaviour
    {
        [Header("Slides")]
        public List<Sprite> slides;
        public Image comicImage;
        public Button backButton;
        public Button nextButton;
        public Button playButton;

        [Header("Fade")]
        public Image fadePanel;
        public float sceneFadeDuration = 1f;
        public float slideFadeDuration = 0.5f;

        private int _currentIndex;
        private bool _isTransitioning;

        void Start()
        {
            fadePanel.gameObject.SetActive(true);
            fadePanel.color = new Color(0, 0, 0, 1);
            UpdateSlide(immediate: true);
            StartCoroutine(FadeIn(sceneFadeDuration));
        }

        public void NextSlide()
        {
            if (_currentIndex < slides.Count - 1 && !_isTransitioning)
            {
                _currentIndex++;
                StartCoroutine(FadeSlideTransition());
            }
        }

        public void PrevSlide()
        {
            if (_currentIndex > 0 && !_isTransitioning)
            {
                _currentIndex--;
                StartCoroutine(FadeSlideTransition());
            }
        }

        public void PlayGame()
        {
            StartCoroutine(FadeOutAndLoad());
        }

        void UpdateSlide(bool immediate = false)
        {
            comicImage.sprite = slides[_currentIndex];
            backButton.gameObject.SetActive(_currentIndex > 0);
            nextButton.gameObject.SetActive(_currentIndex < slides.Count - 1);
            playButton.gameObject.SetActive(_currentIndex == slides.Count - 1);

            if (immediate)
            {
                fadePanel.gameObject.SetActive(false);
            }
        }

        IEnumerator FadeIn(float duration)
        {
            float elapsed = 0f;
            Color color = fadePanel.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                color.a = 1 - Mathf.Clamp01(elapsed / duration);
                fadePanel.color = color;
                yield return null;
            }
            fadePanel.gameObject.SetActive(false);
        }

        IEnumerator FadeOutAndLoad()
        {
            fadePanel.gameObject.SetActive(true);
            float elapsed = 0f;
            Color color = fadePanel.color;
            color.a = 0;
            fadePanel.color = color;

            while (elapsed < sceneFadeDuration)
            {
                elapsed += Time.deltaTime;
                color.a = Mathf.Clamp01(elapsed / sceneFadeDuration);
                fadePanel.color = color;
                yield return null;
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1); // first level
        }

        IEnumerator FadeSlideTransition()
        {
            _isTransitioning = true;
            fadePanel.gameObject.SetActive(true);

            // Fade to black
            float elapsed = 0f;
            Color color = fadePanel.color;
            color.a = 0;
            fadePanel.color = color;
            while (elapsed < slideFadeDuration)
            {
                elapsed += Time.deltaTime;
                color.a = Mathf.Clamp01(elapsed / slideFadeDuration);
                fadePanel.color = color;
                yield return null;
            }

            // Update the slide
            UpdateSlide();

            // Fade back in
            elapsed = 0f;
            while (elapsed < slideFadeDuration)
            {
                elapsed += Time.deltaTime;
                color.a = 1 - Mathf.Clamp01(elapsed / slideFadeDuration);
                fadePanel.color = color;
                yield return null;
            }

            fadePanel.gameObject.SetActive(false);
            _isTransitioning = false;
        }
    }
}
