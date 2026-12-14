using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class DropCounterHUD : MonoBehaviour
    {
        [SerializeField] private Image hudImage;
        [SerializeField] private Sprite[] hudSprites; // 0-8
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float fadeDelay = 1f;
        [SerializeField] private float fadeDuration = 0.5f;

        [SerializeField] private Sprite flashSprite;
        [SerializeField] private Sprite fullSprite;
    
        private int _currentValue = -1;
        private Coroutine _fadeCoroutine;
        private Coroutine _flashCoroutine;

        public void UpdateDropCount(int newValue)
        {
            if (newValue == _currentValue) return;

            _currentValue = newValue;
            hudImage.sprite = hudSprites[Mathf.Clamp(newValue, 0, hudSprites.Length - 1)];

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            canvasGroup.alpha = 1f;
        
            if (_currentValue < hudSprites.Length - 5) // fading when less than half
            {
                _fadeCoroutine = StartCoroutine(FadeOutHUD());
            }
        }


        private IEnumerator FadeOutHUD()
        {
            yield return new WaitForSeconds(fadeDelay);

            var elapsed = 0f;
            var startAlpha = canvasGroup.alpha;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = 0f;
        }
    
        public void FlashFullHUD()
        {
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            canvasGroup.alpha = 1f;
        
            //Debug.Log("flash coroutine entering?");

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            //Debug.Log("flash coroutine entering??");

            _flashCoroutine = StartCoroutine(FlashEffect());

        }

        private IEnumerator FlashEffect()
        {
            const int flashes = 3;
            const float interval = 0.1f;

            for (var i = 0; i < flashes; i++)
            {
                hudImage.sprite = flashSprite;
                yield return new WaitForSeconds(interval);
                hudImage.sprite = fullSprite;
                yield return new WaitForSeconds(interval);
            }

            _flashCoroutine = null;
        }
    }
}