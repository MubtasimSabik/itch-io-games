using Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Controllers
{
    public class ItemSelectorController : MonoBehaviour
    {
        [Header("Setup")]
        public Transform[] itemOptions;
        public ItemSelectorController otherSelector;
        public SelectionPhaseManager manager; 
        public string playerName = "Player1";
        public int startIndex;
    
        [Header("Settings")]
        public float moveCooldown = 0.2f;
        public float inputThreshold = 0.5f;
        public bool isActiveSelector = true;

        private int _currentIndex;
        private float _lastMoveTime;
        private bool _isLocked;
        private bool _jumpReleased;

        void Start()
        {
            if (itemOptions.Length > 0)
            {
                _currentIndex = Mathf.Clamp(startIndex, 0, itemOptions.Length - 1);
                UpdatePosition();
            }
            // else
            // {
            //     Debug.LogWarning($"[{gameObject.name}] No item options assigned.");
            // }

            _jumpReleased = false;
        }
        
        // HANDLE MOVE INPUT
        
        public void HandleMove(InputAction.CallbackContext context)
        {
            if (!isActiveSelector || _isLocked) return;

            var direction = context.ReadValue<float>();

            if (Time.time - _lastMoveTime < moveCooldown || Mathf.Abs(direction) < inputThreshold)
                return;

            if (direction < 0f)
                MoveLeft();
            else if (direction > 0f)
                MoveRight();

            _lastMoveTime = Time.time;
            //Debug.Log($"{playerName} MOVE: {_currentIndex}");
        }
        
        // HANDLE SELECT INPUT

        public void HandleSelect(InputAction.CallbackContext context)
        {
            if (!isActiveSelector || _isLocked) return;

            var input = context.ReadValue<float>();
            
            if (!_jumpReleased)
            {
                if (input == 0f)
                {
                    _jumpReleased = true;
                    //Debug.Log($"{playerName} SELECT: Jump released → Ready for input.");
                }
                return;
            }

            // Only accept actual new press after release
            if (context.performed && input > 0f)
            {
                _isLocked = true;
                //Debug.Log($"{playerName} SELECT: Locked item index {_currentIndex}");
                manager.NotifyItemLocked(playerName, _currentIndex);
            }
        }
        
        private void MoveLeft()
        {
            var currentIndex = _currentIndex;
            var attempts = 0;

            do
            {
                _currentIndex = (_currentIndex - 1 + itemOptions.Length) % itemOptions.Length;
                attempts++;
            }
            while (_currentIndex == otherSelector._currentIndex && attempts < itemOptions.Length);

            if (_currentIndex != currentIndex)
                UpdatePosition();
        }

        private void MoveRight()
        {
            var currentIndex = _currentIndex;
            var attempts = 0;

            do
            {
                _currentIndex = (_currentIndex + 1) % itemOptions.Length;
                attempts++;
            }
            while (_currentIndex == otherSelector._currentIndex && attempts < itemOptions.Length);

            if (_currentIndex != currentIndex)
                UpdatePosition();
        }

        private void UpdatePosition()
        {
            transform.position = itemOptions[_currentIndex].position;
        }

        public int GetCurrentIndex()
        {
            return _currentIndex;
        }
    }
}
