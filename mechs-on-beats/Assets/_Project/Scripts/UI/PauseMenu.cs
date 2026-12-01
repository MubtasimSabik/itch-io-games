using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// In-game pause: Esc / P / pad Start. Resume, Options (Main + FX volume), Exit to Main Menu. Pausing goes
    /// through <see cref="GamePause"/>, which freezes gameplay, the song and the beat clock together.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private OptionsPanel options;
        [SerializeField] private Button resume;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button exitToMenu;
        [SerializeField] private string mainMenuScene = "MainMenu";

        private void Awake()
        {
            resume.onClick.AddListener(() => SetOpen(false));
            optionsButton.onClick.AddListener(OpenOptions);
            exitToMenu.onClick.AddListener(ExitToMenu);
            options.Closed += ShowMain;
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (options != null) options.Closed -= ShowMain;
            // Leaving the scene while paused must not leave the next one frozen.
            if (GamePause.IsPaused) GamePause.SetPaused(false);
        }

        private void Update()
        {
            if (!root.activeSelf)
            {
                if (MenuInput.PausePressed()) SetOpen(true);
                return;
            }
            if (options.gameObject.activeSelf)
            {
                if (MenuInput.BackPressed()) options.Close();
            }
            else if (MenuInput.PausePressed() || MenuInput.BackPressed())
            {
                SetOpen(false);
            }
        }

        private void SetOpen(bool open)
        {
            root.SetActive(open);
            GamePause.SetPaused(open);
            if (open) ShowMain();
            else
            {
                options.gameObject.SetActive(false);
                GameSettings.Save();
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }

        private void OpenOptions()
        {
            mainPanel.SetActive(false);
            options.Open();
        }

        private void ExitToMenu()
        {
            GamePause.SetPaused(false);
            SceneManager.LoadScene(mainMenuScene);
        }
    }
}
