using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Controllers
{
    public class NameEntryController : MonoBehaviour
    {
        public TMP_Text[] letterSlots; // Assign 4 letter UI slots
        public RectTransform selector; // Highlight box
        public int playerIndex; // 0 for P1, 1 for P2

        private readonly char[] _nameChars = { 'A', 'A', 'A', 'A' };
        private int _currentLetterIndex;
        private bool _nameComplete;

        private const float InputCooldown = 0.15f;
        private float _lastInputTime;

        private InputAction _moveAction;
        private InputAction _jumpAction;

        private float _lastMoveValue;

        public void Initialize(int index, InputAction move, InputAction jump)
        {
            playerIndex = index;
            _moveAction = move;
            _jumpAction = jump;

            _moveAction.Enable();
            _jumpAction.Enable();

            UpdateSelector();
        }

        private void Start()
        {
            // Initialize UI
            for (var i = 0; i < letterSlots.Length; i++)
            {
                letterSlots[i].text = _nameChars[i].ToString();
            }
            UpdateSelector();
        }

        private void Update()
        {
            if (_nameComplete) return;

            var inputX = _moveAction.ReadValue<float>();

            if (Time.time > _lastInputTime + InputCooldown)
            {
                if (inputX > 0.5f && _lastMoveValue <= 0.5f)
                {
                    CycleLetter(1);
                    _lastInputTime = Time.time;
                }
                else if (inputX < -0.5f && _lastMoveValue >= -0.5f)
                {
                    CycleLetter(-1);
                    _lastInputTime = Time.time;
                }

                if (_jumpAction.triggered)
                {
                    ConfirmLetter();
                    _lastInputTime = Time.time;
                }
            }

            _lastMoveValue = inputX;
        }

        private void CycleLetter(int direction)
        {
            char current = _nameChars[_currentLetterIndex];
            current = (char)(current + direction);

            if (current > 'Z') current = 'A';
            if (current < 'A') current = 'Z';

            _nameChars[_currentLetterIndex] = current;
            letterSlots[_currentLetterIndex].text = current.ToString();
        }

        private void ConfirmLetter()
        {
            _currentLetterIndex++;
            if (_currentLetterIndex >= letterSlots.Length)
            {
                _nameComplete = true;
                selector.gameObject.SetActive(false);
                NameEntryManager.Instance.RegisterName(playerIndex, new string(_nameChars));
            }
            else
            {
                UpdateSelector();
            }
        }

        private void UpdateSelector()
        {
            if (selector != null && _currentLetterIndex < letterSlots.Length)
            {
                selector.position = letterSlots[_currentLetterIndex].transform.position;
            }
        }
    }
}
