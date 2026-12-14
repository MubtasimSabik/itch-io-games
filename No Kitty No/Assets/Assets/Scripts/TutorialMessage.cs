using TMPro;
using UnityEngine;

namespace Assets.Scripts
{
    public class TutorialMessage : MonoBehaviour
    {
        public GameObject tipPanel;
        public TextMeshProUGUI tipText;

        private static TutorialMessage _instance;

        [TextArea]
        public string defaultMessage = "Press WASD to move the kitty";
        public float displayDuration = 7f;

        void Awake()
        {
            if (_instance == null)
                _instance = this;
            else
                Destroy(gameObject);

            tipPanel.SetActive(false);
        }

        void Start()
        {
            Show(defaultMessage, displayDuration);
        }

        public void Show(string message, float duration = 7f)
        {
            tipText.text = message;
            tipPanel.SetActive(true);

            CancelInvoke(nameof(Hide));
            Invoke(nameof(Hide), duration);
        }

        public void Hide()
        {
            tipPanel.SetActive(false);
        }
    }
}