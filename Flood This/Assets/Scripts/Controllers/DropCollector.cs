using UI;
using UnityEngine;

namespace Controllers
{
    public class DropCollector : MonoBehaviour
    {
        [SerializeField] private DropCounterHUD hudController;
        [SerializeField] private int maxDrops = 8;

        private int _currentDrops;

        public void CollectDrop()
        {

            if (_currentDrops >= maxDrops) return;

            _currentDrops++;
            if (hudController != null)
            {
                hudController.UpdateDropCount(_currentDrops);
            }
        }

        public void ResetDropCount()
        {
            _currentDrops = 0;
            if (hudController != null)
            {
                hudController.UpdateDropCount(_currentDrops);
            }
        }

        public void TriggerFlashHUD()
        {
            if (hudController != null)
            {
                hudController.FlashFullHUD();
            }
        }

        public int CurrentDropCount => _currentDrops;

        public bool IsFull => _currentDrops >= maxDrops;
    }
}
