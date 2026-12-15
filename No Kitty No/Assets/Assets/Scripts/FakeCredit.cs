using UnityEngine;

namespace Assets.Scripts
{
    public class FakeCredit : MonoBehaviour
    {
        public float floatSpeed = 80f;
        public float destroyYThreshold = 600f;
        
        public float swatForce = 300f;
        public float swatRotation = 180f;
        public float swatDuration = 1f;

        private RectTransform _rectTransform;
        private bool _swatted;
        private Vector2 _swatDirection;

        void Start()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        void Update()
        {
            if (_swatted)
            {
                _rectTransform.anchoredPosition += _swatDirection * (swatForce * Time.deltaTime);
                _rectTransform.Rotate(0f, 0f, swatRotation * Time.deltaTime);
            }
            else
            {
                _rectTransform.anchoredPosition += Vector2.up * (floatSpeed * Time.deltaTime);

                if (_rectTransform.anchoredPosition.y > destroyYThreshold)
                {
                    Destroy(gameObject);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_swatted) return;

            if (other.CompareTag("paw"))
            {
                _swatted = true;
                _swatDirection = (Vector2)(transform.position - other.transform.position).normalized;

                FindAnyObjectByType<FakeCreditsController>()?.OnFakeCreditSwatted();
                Invoke(nameof(DestroySelf), swatDuration);
            }
        }

        private void DestroySelf()
        {
            Destroy(gameObject);
        }
    }
}