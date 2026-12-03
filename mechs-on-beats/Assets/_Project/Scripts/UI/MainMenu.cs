using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Title screen: Story (CONTINUE + NEW GAME when a story is in progress, see <see cref="GameProgress"/>), Gauntlet
    /// (locked until Story has been finished once),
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
        [Tooltip("Scenes to load. Story starts with the tutorial (the house); Gauntlet loads its wave arena.")]
        [SerializeField] private string storyScene = "Tutorial";
        [SerializeField] private string gauntletScene = "Gauntlet";

        private void Awake()
        {
            SetUpStory();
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

        /// <summary>
        /// A story in progress (developer 2026-12-03): the Story button becomes CONTINUE (to the saved stage) and a
        /// NEW GAME button (a copy of it, so it looks the same) appears right below it. Otherwise Story starts the tutorial.
        /// </summary>
        private void SetUpStory()
        {
            string saved = GameProgress.SavedStoryScene;
            bool canContinue = !string.IsNullOrEmpty(saved) && saved != storyScene && Application.CanStreamedLevelBeLoaded(saved);
            if (!canContinue)
            {
                story.onClick.AddListener(() => Load(storyScene));
                return;
            }
            var newGame = Instantiate(story.gameObject, story.transform.parent).GetComponent<Button>();
            newGame.name = "NewGame";
            newGame.transform.SetSiblingIndex(story.transform.GetSiblingIndex() + 1);
            newGame.onClick.RemoveAllListeners();
            newGame.onClick.AddListener(() =>
            {
                GameProgress.ClearStoryScene();
                Load(storyScene);
            });
            SetLabel(newGame, "NEW GAME");
            SetLabel(story, "CONTINUE");
            story.onClick.AddListener(() => Load(saved));
        }

        private static void SetLabel(Button button, string text)
        {
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null) label.text = text;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Testing (editor + development builds): jump straight into any scene, e.g. to check a stage's music.
        private static readonly string[] DebugScenes = { "Tutorial", "Stage1", "Stage2", "Stage3", "Stage4", "Gauntlet" };

        private void OnGUI()
        {
            if (!Debug.isDebugBuild) return;
            GUI.Label(new Rect(10, 6, 300, 22), "DEV: load scene");
            for (int i = 0; i < DebugScenes.Length; i++)
                if (GUI.Button(new Rect(10 + i * 110, 28, 104, 32), DebugScenes[i].ToUpperInvariant())) Load(DebugScenes[i]);
        }
#endif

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
