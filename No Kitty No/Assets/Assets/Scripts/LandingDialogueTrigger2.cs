using UnityEngine;

namespace Assets.Scripts
{
    public class LandingDialogueTrigger2 : MonoBehaviour
    {
        [TextArea]
        public string message = "At least the landing was much softer this time..";
        public float duration = 4f;

        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;

            if (other.CompareTag("kitty"))
            {
                _triggered = true;
                DialogueManager.Instance.Show(message, duration);
            }
        }
    }
}