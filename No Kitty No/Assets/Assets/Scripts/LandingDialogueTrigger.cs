using UnityEngine;

namespace Assets.Scripts
{
    public class LandingDialogueTrigger : MonoBehaviour
    {
        [TextArea]
        public string message = "Dammit! I had my space kitty fur just the way I like it!";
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