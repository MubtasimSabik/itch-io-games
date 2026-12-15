using UnityEngine;

namespace Assets.Scripts
{
    public class DialogueTriggerZone : MonoBehaviour
    {
        [TextArea]
        public string message;

        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty") && !_triggered)
            {
                _triggered = true;
                DialogueManager.Instance.Show(message, 4f);
            }
        }
    
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _triggered = false;
                DialogueManager.Instance.Hide(); 
            }
        }
    
   
    }
}