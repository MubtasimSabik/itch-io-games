using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Managers
{
    public class EpilogueManager : MonoBehaviour
    {
        [Header("Scene References")]
        public GameObject blackOverlayObj;
        public Image blackOverlayImage;
        public RectTransform creditsGroup;
        public RectTransform thankYouText;  // Must have CanvasGroup attached
        public Button mainMenuButton;

        [Header("Timing Settings")]
        public float showImageTime = 5f;
        public float fadeDuration = 3f;
        public float thankYouFadeDuration = 2f;
        public float thankYouDisplayTime = 3f;
        public float creditsMoveSpeed = 30f;
        public float creditsEndY = 800f;
        public float idleTimeout = 15f;

        [Header("Cursor")]
        public GameObject cursor;  // Cursor prefab or scene object (disabled at start)
        private GameObject _spawnedCursor;

        private bool _creditsRolling;
        private bool _creditsFinished;
        private float _idleTimer;

        void Start()
        {
            // Initial setup
            blackOverlayObj.SetActive(true);
            blackOverlayImage.color = new Color(0, 0, 0, 0);
            creditsGroup.gameObject.SetActive(false);
            thankYouText.gameObject.SetActive(false);
            mainMenuButton.gameObject.SetActive(false);
            cursor.SetActive(false);

            // Hide system cursor for cinematic
            Cursor.visible = false;

            StartCoroutine(StartSequence());
        }

        void Update()
        {
            if (_creditsRolling)
            {
                creditsGroup.anchoredPosition += Vector2.up * (creditsMoveSpeed * Time.deltaTime);
                if (creditsGroup.anchoredPosition.y >= creditsEndY)
                {
                    _creditsRolling = false;
                    _creditsFinished = true;
                    mainMenuButton.gameObject.SetActive(true);

                    // Enable custom cursor ONCE when main menu appears
                    if (_spawnedCursor == null && cursor != null)
                    {
                        cursor.SetActive(true);
                        _spawnedCursor = cursor;
                    }
                }
            }

            if (_creditsFinished)
            {
                _idleTimer += Time.deltaTime;
                if (_idleTimer >= idleTimeout)
                {
                    ReturnToMainMenu();
                }
            }
        }

        IEnumerator StartSequence()
        {
            yield return new WaitForSeconds(showImageTime);

            // Fade in overlay
            yield return StartCoroutine(FadeInOverlay());

            // Handle Thank You fade
            yield return StartCoroutine(HandleThankYou());

            // Start rolling credits
            creditsGroup.gameObject.SetActive(true);
            _creditsRolling = true;
        }

        IEnumerator FadeInOverlay()
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01(elapsed / fadeDuration) * 0.76f;
                blackOverlayImage.color = new Color(0, 0, 0, alpha);
                yield return null;
            }
        }

        IEnumerator HandleThankYou()
        {
            CanvasGroup thankYouCanvas = thankYouText.GetComponent<CanvasGroup>();

            thankYouText.gameObject.SetActive(true);

            // Fade In
            float elapsed = 0f;
            while (elapsed < thankYouFadeDuration)
            {
                elapsed += Time.deltaTime;
                thankYouCanvas.alpha = Mathf.Clamp01(elapsed / thankYouFadeDuration);
                yield return null;
            }

            // Hold
            yield return new WaitForSeconds(thankYouDisplayTime);

            // Fade Out
            elapsed = 0f;
            while (elapsed < thankYouFadeDuration)
            {
                elapsed += Time.deltaTime;
                thankYouCanvas.alpha = 1 - Mathf.Clamp01(elapsed / thankYouFadeDuration);
                yield return null;
            }

            thankYouText.gameObject.SetActive(false);
        }

        private void ReturnToMainMenu()
        {
            SceneManager.LoadScene(0); // main menu
        }

        public void OnMainMenuClicked()
        {
            _idleTimer = 0;
            ReturnToMainMenu();
        }
    }
}
