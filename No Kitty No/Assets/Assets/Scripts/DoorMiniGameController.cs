using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class DoorMinigameController : MonoBehaviour
    {
        public GameObject googlyEyePanel;
        public GameObject closedDoorPanel;   
        public GameObject openDoorPanel;     
        public GameObject pawCursorUI;
        
        public KittyMovement catMovement;

        private bool _isInRange;
        private bool _started;
        public SceneFader sceneFader;

        void Update()
        {
            if (_isInRange && !_started && Input.GetKeyDown(KeyCode.E))
            {
                _started = true;
                StartCoroutine(StartMinigameSequence());
            }
        }

        private IEnumerator StartMinigameSequence()
        {
            if (catMovement != null)
                catMovement.canMove = false;

            googlyEyePanel.SetActive(false);
            closedDoorPanel.SetActive(false);
            openDoorPanel.SetActive(false);
            if (pawCursorUI != null) pawCursorUI.SetActive(false);
            Cursor.visible = false;

            googlyEyePanel.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            googlyEyePanel.SetActive(false);

            closedDoorPanel.SetActive(true);
            if (pawCursorUI != null) pawCursorUI.SetActive(true);
        }

        public void ShowOpenDoor()
        {
            closedDoorPanel.SetActive(false);
            if (pawCursorUI != null) pawCursorUI.SetActive(false);
            Cursor.visible = true;

            openDoorPanel.SetActive(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = true;
                DialogueManager.Instance.Show("Pressing E unleashes my creativity!", 999f);
            }
        }
    
        public void TriggerSceneChange()
        {
            StartCoroutine(SceneChange());
        }
    
        private IEnumerator SceneChange()
        {
            yield return new WaitForSeconds(0.5f);
            sceneFader.FadeToScene("Dark_Room");
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = false;
                DialogueManager.Instance.Hide();
            }
        }
    }
}