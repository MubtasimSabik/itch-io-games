using TMPro;
using UnityEngine;

namespace Assets.Scripts
{
    public class DialogueBubble : MonoBehaviour
    {
        public GameObject bubbleObject;
        public TextMeshProUGUI  speechText;

        public void Show(string message, float duration = 2f)
        {
            bubbleObject.SetActive(true);
            speechText.text = message;
            CancelInvoke(nameof(Hide));
            Invoke(nameof(Hide), duration);
        }

        private void Hide()
        {
            bubbleObject.SetActive(false);
        }
    }
}