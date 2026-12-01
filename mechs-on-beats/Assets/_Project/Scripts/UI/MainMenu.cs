using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Title screen: Story, Gauntlet (locked until Story has been finished once, see <see cref="GameProgress"/>),
    /// Options, Exit (hidden on the web, where a page can't quit).
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private OptionsPanel options;
        [SerializeField] private Button story;
        [SerializeField] private Button gauntlet;
        [SerializeField] private Text gauntletLockNote;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button exit;
        [Tooltip("Scenes to load. Story starts with the tutorial (the house); Gauntlet uses the test arena until it exists.")]
        [SerializeField] private string storyScene = "Tutorial";
        [SerializeField] private string gauntletScene = "Sandbox";

        private void Awake()
        {
            story.onClick.AddListener(() => Load(storyScene));
            gauntlet.onClick.AddListener(() => Load(gauntletScene));
            optionsButton.onClick.AddListener(OpenOptions);
            exit.onClick.AddListener(Quit);
            options.Closed += ShowMain;

            bool unlocked = GameProgress.GauntletUnlocked;
            gauntlet.interactable = unlocked;
            gauntletLockNote.gameObject.SetActive(!unlocked);
            if (gauntlet.TryGetComponent(out NeonButton neon)) neon.Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
            exit.gameObject.SetActive(false);
#endif
            options.gameObject.SetActive(false);
        }

        private void Start() => ShowMain();

        private void OnDestroy()
        {
            if (options != null) options.Closed -= ShowMain;
        }

        private void Update()
        {
            if (options.gameObject.activeSelf && MenuInput.BackPressed()) options.Close();
            // Mouse users can click empty space and lose the selection; bring it back for keyboard/pad.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && mainPanel.activeSelf
                && (Keyboard() || Pad()))
                EventSystem.current.SetSelectedGameObject(story.gameObject);
        }

        private static bool Keyboard() => UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame;
        private static bool Pad() => UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.1f;

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(story.gameObject);
        }

        private void OpenOptions()
        {
            mainPanel.SetActive(false);
            options.Open();
        }

        private void Load(string scene)
        {
            // The click unlocked browser audio, so the level can start the song straight away.
            SongStarter.GestureAlreadyHappened = true;
            SceneManager.LoadScene(scene);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
