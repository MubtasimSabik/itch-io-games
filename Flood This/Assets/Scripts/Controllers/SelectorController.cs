using Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Controllers
{
    public class SelectorController : MonoBehaviour
    {
        [Header("Setup")]
        public Transform[] antOptions; 
        public SelectionPhaseManager manager; 
        public bool isLocked;
        public int startIndex;

        [Header("Movement Settings")]
        public float moveCooldown = 0.2f; 
        public float inputThreshold = 0.5f; 
    
        public SelectorController otherSelector;
        public string playerName = "Player1";
        public bool isActiveSelector = true;
    
        private int _currentIndex;
        private float _lastMoveTime;
        private Image _selectorImage;

        void Awake()
        {
            _selectorImage = GetComponent<Image>();
        }
    
        void Start()
        {
            if (antOptions.Length > 0)
            {
                _currentIndex = Mathf.Clamp(startIndex, 0, antOptions.Length - 1);
                UpdatePosition();
            }
            // else
            // {
            //     Debug.LogWarning($"[{gameObject.name}] No ant options assigned to selector.");
            // }
        }

        public void HandleMove(InputAction.CallbackContext context)
        {
            if (!isActiveSelector || isLocked) return;
        
            var value = context.ReadValue<float>();
            OnMove(value);
        }
    
  
        public void HandleSelect(InputAction.CallbackContext context)
        {
            if (!isActiveSelector || isLocked) return;

            isLocked = true;
            //gameObject.SetActive(false); // hide selector

            //Debug.Log($"{playerName} locked ant at index {_currentIndex}");

            manager.NotifySelectorLocked(playerName, _currentIndex);
        }
    
        private void SetGreyedOut(bool greyed)
        {
            if (_selectorImage != null)
            {
                _selectorImage.color = greyed ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            }
        }


    
        private void OnMove(float direction)
        {
            Debug.Log($"{gameObject.name} OnMove: {direction}");

            if (Time.time - _lastMoveTime < moveCooldown || Mathf.Abs(direction) < inputThreshold)
                return;

            if (direction < 0f)
                MoveLeft();
            else if (direction > 0f)
                MoveRight();

            _lastMoveTime = Time.time;
        }

        private void MoveLeft()
        {
            var currentIndex = _currentIndex;
            var attempts = 0;

            do
            {
                _currentIndex = (_currentIndex - 1 + antOptions.Length) % antOptions.Length;
                attempts++;
            }
            while (_currentIndex == otherSelector._currentIndex && attempts < antOptions.Length);

            if (_currentIndex != currentIndex)
                UpdatePosition();
        }

        private void MoveRight()
        {
            var currentIndex = _currentIndex;
            var attempts = 0;

            do
            {
                _currentIndex = (_currentIndex + 1) % antOptions.Length;
                attempts++;
            }
            while (_currentIndex == otherSelector._currentIndex && attempts < antOptions.Length);

            if (_currentIndex != currentIndex)
                UpdatePosition();
        }


        private void UpdatePosition()
        {
            if (_currentIndex >= 0 && _currentIndex < antOptions.Length)
            {
                transform.position = antOptions[_currentIndex].position;
            }
            else
            {
                Debug.LogWarning($"[{gameObject.name}] Invalid _currentIndex {_currentIndex}");
            }
        }

        public int GetCurrentIndex()
        {
            return _currentIndex;
        }
    }
}
