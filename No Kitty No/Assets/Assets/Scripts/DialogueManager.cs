using TMPro;
using UnityEngine;

namespace Assets.Scripts
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance;

        public GameObject dialoguePanel;
        public TextMeshProUGUI dialogueText;

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(gameObject);

            dialoguePanel.SetActive(false);
        }

        public void Show(string message, float duration = 3f)
        {
            dialogueText.text = message;
            dialoguePanel.SetActive(true);
            CancelInvoke(nameof(Hide));
            Invoke(nameof(Hide), duration);
        }

        public void Hide()
        {
            if (this == null) return;
            dialoguePanel.SetActive(false);
            CancelInvoke(nameof(Hide)); 
        }
    }
}