using Managers;
using UnityEngine;
using Menu;

namespace Player
{
    public class BarrierSwitcher : MonoBehaviour
    {
        public GameObject[] barriers;  // Array to hold Barrier_Basic, Barrier_Bounce, and Barrier_Reflect
        private int _currentBarrierIndex; // Index to keep track of the active barrier
        private BarrierUIManager _uiManager;

        void Start()
        {
            _currentBarrierIndex = 0;
            _uiManager = FindFirstObjectByType<BarrierUIManager>();
            SetActiveBarrier();
        }

        void Update()
        {
            if (!PauseMenu.IsPaused && GameInput.Player.Change.WasPressedThisFrame())
            {
                CycleToNextAvailableBarrier();
            }
        }

        private void CycleToNextAvailableBarrier()
        {
            int startIndex = _currentBarrierIndex;
            int barrierCount = barriers.Length;

            for (int i = 1; i <= barrierCount; i++)
            {
                int nextIndex = (startIndex + i) % barrierCount; // Get the next index, wrapping around
                if (_uiManager.CanUseBarrier(nextIndex)) // Check if the barrier type has any available barriers
                {
                    _currentBarrierIndex = nextIndex;
                    SetActiveBarrier();
                    _uiManager.UpdateBarrierUI();
                    return;
                }
            }

            //Debug.LogWarning("No available barriers to switch to!");
        }

        private void SetActiveBarrier()
        {
            for (int i = 0; i < barriers.Length; i++)
            {
                barriers[i].SetActive(i == _currentBarrierIndex);
            }
        }

        public GameObject GetCurrentBarrier()
        {
            return barriers[_currentBarrierIndex];
        }

        public int GetCurrentBarrierIndex()
        {
            return _currentBarrierIndex;
        }
    }
}
