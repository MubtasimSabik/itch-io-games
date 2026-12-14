using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class DuckReaction : MonoBehaviour
    {
        private int _swatCount;
        public int swatThreshold = 20;
        public DuckMiniGameController controller;

        private Coroutine _swingCoroutine;
        private bool _windowBroken;

        public void OnSwatted()
        {
            _swatCount++;

            if (_swingCoroutine != null)
            {
                StopCoroutine(_swingCoroutine);
            }

            _swingCoroutine = StartCoroutine(SwingDuck());

            if (_swatCount >= swatThreshold && !_windowBroken)
            {
                _windowBroken = true;
                controller.StartCoroutine(controller.BreakWindowAndExit());
            }
        }

        private IEnumerator SwingDuck()
        {
            float time = 0f;
            float duration = 1.2f;
            float angle = 40f;

            while (time < duration)
            {
                float t = time / duration;
                float rot = Mathf.Sin(t * Mathf.PI * 2) * angle;
                transform.rotation = Quaternion.Euler(0, 0, rot);
                time += Time.deltaTime;
                yield return null;
            }

            transform.rotation = Quaternion.identity;
            _swingCoroutine = null;
        }
    }
}