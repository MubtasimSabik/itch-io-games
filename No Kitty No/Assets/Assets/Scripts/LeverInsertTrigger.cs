using UnityEngine;

namespace Assets.Scripts
{
    public class LeverInsertTrigger : MonoBehaviour
    {
        public GameObject heldLeverUI;
        public GameObject closedDoorPanel;
        public GameObject openDoorPanel;
        public DoorMinigameController miniGameController;

        private bool _inserted;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_inserted) return;

            if (other.CompareTag("paw") && heldLeverUI.activeSelf)
            {
                _inserted = true;

                heldLeverUI.SetActive(false);
                closedDoorPanel.SetActive(false);
                openDoorPanel.SetActive(true);

                miniGameController.TriggerSceneChange();
            }
        }
    
    }
}