using UnityEngine;

namespace Environmental
{
    public class HintBoxController : MonoBehaviour
    {
        [Header("Terminal Components")]
        public GameObject hintPrompt;      

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                ShowEPrompt(true);
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                ShowEPrompt(false);
            }
        }
    
        private void ShowEPrompt(bool show)
        {
            if (hintPrompt != null) hintPrompt.SetActive(show);
        }
    }
}
