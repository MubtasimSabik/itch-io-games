using UnityEngine;

namespace Mechanics
{
    public class InstructionTrigger : MonoBehaviour
    {
        public GameObject panelToToggle;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player_1") || other.CompareTag("Player_2"))
            {
                if (panelToToggle != null)
                { 
                    panelToToggle.SetActive(true);  
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (panelToToggle != null)
            { 
                panelToToggle.SetActive(false);  
            }
        }
    }
}