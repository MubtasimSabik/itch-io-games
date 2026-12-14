using UnityEngine;

namespace Assets.Scripts
{
    public class PlayerKiteController : MonoBehaviour
    {
        public float moveSpeed = 300f;
        public RectTransform kiteRect;

        public float minX = -500f;
        public float maxX = 500f;
        public float minY = -300f;
        public float maxY = 300f;

        void Update()
        {
            if (kiteRect == null) return;

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
            Vector2 moveDelta = input * (moveSpeed * Time.deltaTime);

            Vector2 newPos = kiteRect.anchoredPosition + moveDelta;
            
            newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
            newPos.y = Mathf.Clamp(newPos.y, minY, maxY);

            kiteRect.anchoredPosition = newPos;
        }
    }
}