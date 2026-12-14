using UnityEngine;

namespace Assets.Scripts
{
    public class MinigamePrompt : MonoBehaviour
    {
        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty") && !_triggered)
            {
                _triggered = true;
                DialogueManager.Instance.Show("If I press E, I can play with my toy", 999f);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty") && _triggered)
            {
                _triggered = false;
                DialogueManager.Instance.Hide(); 
            }
        }
    }
}