using UnityEngine;

namespace Assets.Scripts
{
    public class PawControl : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Canvas _canvas;
        
        public float topLimitY = -240f;
        public float leftLimitX = -300f;
        public float rightLimitX = 300f;
        
        public Vector2 initialPosition = new Vector2(339f, -402f);

        private bool _initialized = false;

        void Start()
        {
            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            Cursor.visible = false;

            // Start the paw at the designated location
            _rectTransform.anchoredPosition = initialPosition;
            _initialized = true;
        }

        void Update()
        {
            if (!_initialized || _canvas == null || _canvas.renderMode != RenderMode.ScreenSpaceCamera || _canvas.worldCamera == null)
                return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvas.transform as RectTransform,
                    Input.mousePosition,
                    _canvas.worldCamera,
                    out var mousePos))
            {
                // Clamp X and Y
                mousePos.y = Mathf.Min(mousePos.y, topLimitY);
                mousePos.x = Mathf.Clamp(mousePos.x, leftLimitX, rightLimitX);

                _rectTransform.anchoredPosition = mousePos;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("duck"))
            {
                DuckReaction duck = other.GetComponent<DuckReaction>();
                if (duck != null)
                {
                    duck.OnSwatted();
                }
            }

            if (other.CompareTag("lever"))
            {
                LeverInteraction lever = other.transform.parent.GetComponent<LeverInteraction>();
                if (lever != null)
                {
                    lever.ToggleLever();
                }
            }
        }

        private void OnDisable()
        {
            Cursor.visible = true;
        }
    }
}
