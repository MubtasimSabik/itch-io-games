using System.Collections;
using Controllers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Managers
{
    public class StartManager : MonoBehaviour
    {
        public GameObject pressStartText;
        public CanvasGroup backgroundCanvasGroup;
        public GameObject menuPanel;

        public GameObject highscorePanel; // Assign in inspector
        private HighscoreDisplayTitle _highscoreDisplay;

        private InputAction _startAction;
        private InputAction _selectAction;

        private bool _menuOpened;
        private bool _highscoreOpened;

        public static bool SkipToMenu;
        public static bool AntSelected;

        private void Awake()
        {
            // A new visit to the title always starts with the menu unlocked.
            AntSelected = false;
        }

        private IEnumerator Start()
        {
            yield return null; // waiting one frame

            if (HighscoreManager.Instance == null)
            {
                var managerGo = new GameObject("HighscoreManager (Auto)");
                managerGo.AddComponent<HighscoreManager>();
                //Debug.Log("HighscoreManager was missing — created on the fly.");
            }
            
            _highscoreDisplay = highscorePanel.GetComponent<HighscoreDisplayTitle>();
            highscorePanel.SetActive(false);

            if (SkipToMenu)
            {
                pressStartText.SetActive(false);
                menuPanel.SetActive(true);
                backgroundCanvasGroup.alpha = 180f / 255f;
                _menuOpened = true;
            }
            else
            {
                pressStartText.SetActive(true);
                menuPanel.SetActive(false);
                backgroundCanvasGroup.alpha = 1f;
                _menuOpened = false;
            }

            SkipToMenu = false;
        }


        void OnEnable()
        {
            _startAction = new InputAction("Start");
            _startAction.AddBinding("<Keyboard>/enter");
            
            _selectAction = new InputAction("Select");
            _selectAction.AddBinding("<Keyboard>/space");
            _selectAction.AddBinding("<Keyboard>/numpadPlus");
            
            //_selectAction.AddBinding("<Joystick>/button9");
            // _startAction.AddBinding("<Gamepad>/start");
            // _startAction.AddBinding("<Joystick>/button10");


            _startAction.performed += OnStartPressed;
            _selectAction.performed += OnSelectPressed;

            _startAction.Enable();
            _selectAction.Enable();
        }

        void OnDisable()
        {
            _startAction.performed -= OnStartPressed;
            _selectAction.performed -= OnSelectPressed;

            _startAction.Disable();
            _selectAction.Disable();
        }

        private void OnStartPressed(InputAction.CallbackContext ctx)
        {
            if (AntSelected)
            {
                //Debug.Log("Start pressed — Menu locked after ant selection.");
                return;
            }

            _menuOpened = !_menuOpened;
            
            if (_menuOpened && _highscoreOpened)
            {
                _highscoreOpened = false;
                highscorePanel.SetActive(false);
            }

            pressStartText.SetActive(!_menuOpened);
            menuPanel.SetActive(_menuOpened);

            if (backgroundCanvasGroup != null)
                backgroundCanvasGroup.alpha = _menuOpened ? 180f / 255f : 1f;

            //Debug.Log($"Start pressed on {ctx.control.device.displayName}. Menu toggled: {_menuOpened}");
        }

        private void OnSelectPressed(InputAction.CallbackContext ctx)
        {
            if (AntSelected)
            {
                //Debug.Log("Select pressed — Input locked after ant selection.");
                return;
            }

            //Debug.Log("Select button pressed");
            _highscoreOpened = !_highscoreOpened;

            // Close menu panel if highscore is opening (unless locked)
            if (_highscoreOpened)
            {
                if (_menuOpened)
                {
                    _menuOpened = false;
                    menuPanel.SetActive(false);
                    pressStartText.SetActive(true);
                }

                highscorePanel.SetActive(true);

                if (_highscoreDisplay != null)
                {
                    _highscoreDisplay.DisplayScores();
                }
            }
            else
            {
                highscorePanel.SetActive(false);
            }

            if (backgroundCanvasGroup != null)
                backgroundCanvasGroup.alpha = _highscoreOpened ? 180f / 255f : 1f;

            //Debug.Log($"Select pressed. Highscore panel: {(_highscoreOpened ? "shown" : "hidden")}");
        }


        public static void LockMenuAfterSelection()
        {
            AntSelected = true;
        }
    }
}
