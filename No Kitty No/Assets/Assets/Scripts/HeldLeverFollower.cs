using TMPro;
using UnityEngine;

namespace Assets.Scripts
{
    public class HeldLeverFollower : MonoBehaviour
    {
        public RectTransform pawRect;
        public Vector2 offset = new Vector2(30f, -30f);
        public TextMeshProUGUI pickupText;
    
        private bool _hasShownText;
    
        void Update()
        {
            if (pawRect == null) return;
            transform.position = pawRect.position + (Vector3)offset;
        
            if (!_hasShownText && pickupText != null && gameObject.activeSelf)
            {
                _hasShownText = true;
                StartCoroutine(ShowPickupText());
            }
        }
    
        private System.Collections.IEnumerator ShowPickupText()
        {
            pickupText.gameObject.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            pickupText.gameObject.SetActive(false);
        }
    }
}