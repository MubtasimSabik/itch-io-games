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

        [Header("Title screen")]
        [Tooltip("Loops on the title screen (developer 2026-12-03: the tutorial's track).")]
        [SerializeField] private AudioClip menuMusic;
        [Tooltip("Shown once per session after the loading screen, before the menu.")]
        [SerializeField] private string controlsNotice = "This game allows both Gamepad and Keyboard controls";
        [SerializeField] private float noticeTime = 3.5f;

        private static bool noticeShown;
        private AudioSource music;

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
            if (!unlocked) PutLockNoteOnButton();
            if (gauntlet.TryGetComponent(out NeonButton neon)) neon.Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
            exit.gameObject.SetActive(false);
#endif
            options.gameObject.SetActive(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => noticeShown = false;

        /// <summary>
        /// Locked Gauntlet (developer 2026-12-03): the note sits on the greyed-out button itself, under its label, instead
        /// of hanging below it. Once the story is beaten the note is hidden and the label stays centred.
        /// </summary>
        private void PutLockNoteOnButton()
        {
            var label = gauntlet.GetComponentInChildren<Text>(true);
            if (label != null && label != gauntletLockNote) label.rectTransform.anchoredPosition += new Vector2(0f, 11f);
            gauntletLockNote.text = "BEAT STORY TO UNLOCK";
            gauntletLockNote.fontSize = 17;
            gauntletLockNote.color = new Color(0.72f, 0.72f, 0.82f);
            var shadow = gauntletLockNote.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;
            var rt = gauntletLockNote.rectTransform;
            rt.anchoredPosition = new Vector2(0f, -17f);
            rt.sizeDelta = new Vector2(440f, 24f);
        }

        private void Start()
        {
            PlayMenuMusic();
            if (!noticeShown && !string.IsNullOrEmpty(controlsNotice))
            {
                noticeShown = true;
                StartCoroutine(ShowNoticeThenMenu());
                return;
            }
            ShowMain();
        }

        private void PlayMenuMusic()
        {
            if (menuMusic == null) return;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = menuMusic;
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.volume = GameSettings.MusicVolume;
            music.Play(); // on the web the browser holds it until the first key / click, then it plays
        }

        /// <summary>
        /// The controls notice on black after the loading screen (developer 2026-12-03); any key or button skips it.
        /// The menu stays hidden meanwhile, so that press can't also press a menu button.
        /// </summary>
        private System.Collections.IEnumerator ShowNoticeThenMenu()
        {
            mainPanel.SetActive(false);
            var card = BuildNotice();
            yield return null;
            for (float t = 0f; t < noticeTime && !SongStarter.AnyInputThisFrame(); t += Time.unscaledDeltaTime)
            {
                card.alpha = Mathf.Clamp01(t / 0.5f);
                yield return null;
            }
            yield return null; // let the skipping press end before the menu can see it
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                card.alpha = 1f - t / 0.4f;
                yield return null;
            }
            Destroy(card.gameObject);
            ShowMain();
        }

        private CanvasGroup BuildNotice()
        {
            var canvasGo = new GameObject("ControlsNotice", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var bg = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(canvasGo.transform, false);
            bg.color = new Color(0.02f, 0.02f, 0.06f, 1f);
            Stretch(bg.rectTransform);
            NoticeText(canvasGo.transform, controlsNotice, 44, FontStyle.Bold, new Color(0.62f, 0.96f, 1f), 0f);
            return group;
        }

        private static void NoticeText(Transform parent, string content, int size, FontStyle style, Color color, float y)
        {
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = content;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1700f, 80f);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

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
            if (music != null) music.volume = GameSettings.MusicVolume; // follows the Options slider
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
            MenuSelect.Select(story.gameObject);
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
