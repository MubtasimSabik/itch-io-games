using System.Collections.Generic;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds the menus from code (NRB/Build Menus):
    /// - Prefabs/PauseMenu.prefab: Resume / Options / Exit to Main Menu over a dimmed screen.
    /// - Scenes/MainMenu.unity: title, Story / Gauntlet (locked until story is done) / Options / Exit.
    /// - Options panel (Main + FX volume, Back) shared by both.
    /// - Build settings: MainMenu first, then Sandbox. The pause menu + an EventSystem go into Sandbox.
    /// Neon style: dark navy plates, thin cyan borders, magenta accent on the selected button, glowing title.
    /// </summary>
    public static class MenuBuilder
    {
        public const string PausePrefabPath = "Assets/_Project/Prefabs/PauseMenu.prefab";
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string SandboxScenePath = "Assets/_Project/Scenes/Sandbox.unity";

        private static readonly Color Navy = BuilderUtils.Hex("#0B0A1F");
        private static readonly Color Cyan = BuilderUtils.Hex("#00F0FF");
        private static readonly Color Magenta = BuilderUtils.Hex("#FF2BD6");
        private static readonly Color Violet = BuilderUtils.Hex("#8A5CFF");
        // Opaque: uGUI Outline draws offset copies of the graphic behind it, so a see-through plate tints itself.
        private static readonly Color Plate = new Color(0.08f, 0.07f, 0.18f, 1f);

        private static Font font;
        private static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        [MenuItem("NRB/Build Menus")]
        public static void BuildAll()
        {
            // Save rather than prompt: a modal dialog would block automation.
            EditorSceneManager.SaveOpenScenes();
            BuildPausePrefab();
            BuildMainMenuScene();
            SetBuildScenes();
            EditorSceneManager.OpenScene(SandboxScenePath);
            AddPauseMenuToOpenScene();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[NRB] Menus built: MainMenu scene, PauseMenu in Sandbox, build order MainMenu → Sandbox.");
        }

        // ---------- Pause menu ----------

        public static GameObject BuildPausePrefab()
        {
            var canvas = NewCanvas("PauseMenu", 100);
            var menu = canvas.AddComponent<PauseMenu>();

            var root = NewRect("Root", canvas.transform);
            Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(Navy.r, Navy.g, Navy.b, 0.82f);

            var main = NewPanel("Main", root, new Vector2(560f, 520f));
            Title(main, "PAUSED", 72, new Vector2(0f, 190f));
            NeonLine(main, new Vector2(0f, 130f), 380f, Magenta);
            var stack = ButtonStack(main, new Vector2(0f, -40f));
            var resume = NeonButton(stack, "RESUME");
            var options = NeonButton(stack, "OPTIONS");
            var exit = NeonButton(stack, "EXIT TO MAIN MENU");

            var optionsPanel = BuildOptionsPanel(root);

            BuilderUtils.SetRef(menu, "root", root.gameObject);
            BuilderUtils.SetRef(menu, "mainPanel", main.gameObject);
            BuilderUtils.SetRef(menu, "options", optionsPanel);
            BuilderUtils.SetRef(menu, "resume", resume);
            BuilderUtils.SetRef(menu, "optionsButton", options);
            BuilderUtils.SetRef(menu, "exitToMenu", exit);
            root.gameObject.SetActive(false);

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(canvas, PausePrefabPath);
            Object.DestroyImmediate(canvas);
            Debug.Log("[NRB] Built " + PausePrefabPath);
            return prefab;
        }

        /// <summary>Adds the pause menu and an EventSystem to the open scene (skips what's there).</summary>
        public static void AddPauseMenuToOpenScene()
        {
            if (Object.FindAnyObjectByType<PauseMenu>() == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
                if (prefab == null) prefab = BuildPausePrefab();
                PrefabUtility.InstantiatePrefab(prefab);
            }
            EnsureEventSystem();

            // The Music option drives the song's AudioSource.
            var clock = Object.FindAnyObjectByType<NeonRhythmBrawl.Core.BeatClock>();
            if (clock != null && clock.GetComponent<NeonRhythmBrawl.Core.MusicVolume>() == null)
                clock.gameObject.AddComponent<NeonRhythmBrawl.Core.MusicVolume>();

            // The pause menu's options replaced the old IMGUI VolumeControl; its script is gone, so strip the
            // leftover "missing script" components.
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // ---------- Main menu ----------

        public static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Navy;
            camGo.AddComponent<AudioListener>();

            var canvas = NewCanvas("MainMenu", 10);
            var menu = canvas.AddComponent<MainMenu>();

            var bg = NewRect("Background", canvas.transform);
            Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = Navy;
            // Neon scenery: horizon lines and a faint grid floor glow.
            Decor(bg, new Vector2(0f, -330f), 1920f, 4f, Cyan * 0.9f);
            Decor(bg, new Vector2(0f, -300f), 1920f, 2f, Magenta * 0.6f);
            Decor(bg, new Vector2(0f, 330f), 1920f, 2f, Violet * 0.5f);
            for (int i = -4; i <= 4; i++) Decor(bg, new Vector2(i * 220f, -420f), 2f, 180f, Violet * 0.35f);

            var main = NewPanel("Main", canvas.transform, new Vector2(900f, 820f), transparent: true);
            var title = Title(main, "MECHS ON BEATS", 104, new Vector2(0f, 300f));
            title.rectTransform.sizeDelta = new Vector2(1400f, 130f);
            var sub = MakeText(main, "Subtitle", "HIT ON THE BEAT", 30, Magenta, new Vector2(0f, 215f), new Vector2(900f, 40f));
            sub.fontStyle = FontStyle.Bold;

            var stack = ButtonStack(main, new Vector2(0f, -90f));
            var story = NeonButton(stack, "STORY");
            var gauntlet = NeonButton(stack, "GAUNTLET");
            // Highlighted hint under the greyed-out button: bright magenta with a dark drop so it pops.
            var lockNote = MakeText(gauntlet.transform, "LockNote", "FINISH STORY ONCE TO UNLOCK", 20,
                Magenta, new Vector2(0f, -46f), new Vector2(520f, 28f));
            lockNote.fontStyle = FontStyle.Bold;
            var noteShadow = lockNote.gameObject.AddComponent<Shadow>();
            noteShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            noteShadow.effectDistance = new Vector2(2f, -2f);
            var options = NeonButton(stack, "OPTIONS");
            var exit = NeonButton(stack, "EXIT");

            var optionsPanel = BuildOptionsPanel(canvas.transform);

            BuilderUtils.SetRef(menu, "mainPanel", main.gameObject);
            BuilderUtils.SetRef(menu, "options", optionsPanel);
            BuilderUtils.SetRef(menu, "story", story);
            BuilderUtils.SetRef(menu, "gauntlet", gauntlet);
            BuilderUtils.SetRef(menu, "gauntletLockNote", lockNote);
            BuilderUtils.SetRef(menu, "optionsButton", options);
            BuilderUtils.SetRef(menu, "exit", exit);

            EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log("[NRB] Built " + MainMenuScenePath);
        }

        private static void SetBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MainMenuScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != MainMenuScenePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---------- Options ----------

        private static OptionsPanel BuildOptionsPanel(Transform parent)
        {
            var panel = NewPanel("Options", parent, new Vector2(760f, 600f));
            Title(panel, "OPTIONS", 64, new Vector2(0f, 230f));
            NeonLine(panel, new Vector2(0f, 175f), 420f, Magenta);

            var main = NeonSlider(panel, "MAIN VOLUME", new Vector2(0f, 95f), out var mainValue);
            var music = NeonSlider(panel, "MUSIC", new Vector2(0f, 10f), out var musicValue);
            var fx = NeonSlider(panel, "FX", new Vector2(0f, -75f), out var fxValue);
            music.minValue = fx.minValue = NeonRhythmBrawl.Core.GameSettings.MinMixVolume;

            var backStack = ButtonStack(panel, new Vector2(0f, -205f));
            var back = NeonButton(backStack, "<  BACK");

            // Explicit navigation: up/down moves between the rows, left/right stays on the slider.
            SetVerticalNav(main, music, fx, back);

            var options = panel.gameObject.AddComponent<OptionsPanel>();
            BuilderUtils.SetRef(options, "mainVolume", main);
            BuilderUtils.SetRef(options, "musicVolume", music);
            BuilderUtils.SetRef(options, "fxVolume", fx);
            BuilderUtils.SetRef(options, "mainValue", mainValue);
            BuilderUtils.SetRef(options, "musicValue", musicValue);
            BuilderUtils.SetRef(options, "fxValue", fxValue);
            BuilderUtils.SetRef(options, "back", back);
            panel.gameObject.SetActive(false);
            return options;
        }

        private static void SetVerticalNav(params Selectable[] order)
        {
            for (int i = 0; i < order.Length; i++)
            {
                var nav = order[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = i > 0 ? order[i - 1] : null;
                nav.selectOnDown = i < order.Length - 1 ? order[i + 1] : null;
                order[i].navigation = nav;
            }
        }

        // ---------- Widgets ----------

        private static GameObject NewCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Centred panel: dark plate with a cyan border and a magenta inner rim (unless transparent).</summary>
        private static RectTransform NewPanel(string name, Transform parent, Vector2 size, bool transparent = false)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            if (!transparent)
            {
                var img = rt.gameObject.AddComponent<Image>();
                img.color = Plate;
                var outer = rt.gameObject.AddComponent<Outline>();
                outer.effectColor = Cyan;
                outer.effectDistance = new Vector2(3f, 3f);
                var glow = rt.gameObject.AddComponent<Shadow>();
                glow.effectColor = new Color(Magenta.r, Magenta.g, Magenta.b, 0.6f);
                glow.effectDistance = new Vector2(8f, -8f);
            }
            return rt;
        }

        private static Text MakeText(Transform parent, string name, string value, int size, Color color, Vector2 pos, Vector2 box)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Glowing title: cyan with a magenta drop and a soft cyan halo.</summary>
        private static Text Title(Transform parent, string value, int size, Vector2 pos)
        {
            var t = MakeText(parent, "Title", value, size, Cyan, pos, new Vector2(900f, size * 1.3f));
            t.fontStyle = FontStyle.Bold;
            var drop = t.gameObject.AddComponent<Shadow>();
            drop.effectColor = Magenta;
            drop.effectDistance = new Vector2(5f, -5f);
            var halo = t.gameObject.AddComponent<Outline>();
            halo.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f);
            halo.effectDistance = new Vector2(2f, 2f);
            return t;
        }

        private static void NeonLine(Transform parent, Vector2 pos, float width, Color color)
        {
            var rt = NewRect("Line", parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 3f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static void Decor(Transform parent, Vector2 pos, float w, float h, Color color)
        {
            var rt = NewRect("Neon", parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(w, h);
            var img = rt.gameObject.AddComponent<Image>();
            color.a = Mathf.Clamp01(color.a);
            img.color = color;
            img.raycastTarget = false;
        }

        private static RectTransform ButtonStack(Transform parent, Vector2 pos)
        {
            var rt = NewRect("Buttons", parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(520f, 400f);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 34f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return rt;
        }

        private static Button NeonButton(Transform parent, string label)
        {
            var rt = NewRect(label.Trim('<', ' ').Replace(" ", "") + "Button", parent);
            rt.sizeDelta = new Vector2(460f, 66f);
            var plate = rt.gameObject.AddComponent<Image>();
            plate.color = Plate;
            var border = rt.gameObject.AddComponent<Outline>();
            border.effectColor = Cyan;
            border.effectDistance = new Vector2(2f, 2f);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None; // NeonButton does the visuals
            var nav = button.navigation;
            nav.mode = Navigation.Mode.Vertical;
            button.navigation = nav;

            var text = MakeText(rt, "Label", label, 30, Cyan, Vector2.zero, new Vector2(460f, 66f));
            text.fontStyle = FontStyle.Bold;

            var neon = rt.gameObject.AddComponent<NeonButton>();
            BuilderUtils.SetRef(neon, "plate", plate);
            BuilderUtils.SetRef(neon, "border", border);
            BuilderUtils.SetRef(neon, "label", text);
            return button;
        }

        private static Slider NeonSlider(Transform parent, string label, Vector2 pos, out Text valueText)
        {
            var row = NewRect(label.Replace(" ", "") + "Row", parent);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = pos;
            row.sizeDelta = new Vector2(640f, 60f);

            var name = MakeText(row, "Label", label, 26, Cyan, new Vector2(-220f, 0f), new Vector2(220f, 40f));
            name.alignment = TextAnchor.MiddleLeft;
            name.fontStyle = FontStyle.Bold;
            valueText = MakeText(row, "Value", "100%", 26, Color.white, new Vector2(275f, 0f), new Vector2(90f, 40f));
            valueText.alignment = TextAnchor.MiddleRight;

            var sliderRt = NewRect("Slider", row);
            sliderRt.anchorMin = sliderRt.anchorMax = sliderRt.pivot = new Vector2(0.5f, 0.5f);
            sliderRt.anchoredPosition = new Vector2(40f, 0f);
            sliderRt.sizeDelta = new Vector2(320f, 18f);

            var track = NewRect("Track", sliderRt);
            Stretch(track);
            track.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.26f, 1f);
            var trackBorder = track.gameObject.AddComponent<Outline>();
            trackBorder.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f);

            var fillArea = NewRect("FillArea", sliderRt);
            Stretch(fillArea);
            var fill = NewRect("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(1f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.gameObject.AddComponent<Image>().color = Cyan;

            var handleArea = NewRect("HandleArea", sliderRt);
            Stretch(handleArea);
            var handle = NewRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(22f, 34f);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Magenta;
            var handleGlow = handle.gameObject.AddComponent<Outline>();
            handleGlow.effectColor = new Color(1f, 1f, 1f, 0.6f);

            var slider = sliderRt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            var colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(1f, 0.85f, 1f);
            colors.colorMultiplier = 1.4f;
            slider.colors = colors;
            return slider;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // Wire the template's UI action map (keyboard, mouse, gamepad). AssignDefaultActions() can't make
            // asset-backed references in edit mode, so bind each action from the project asset.
            var module = go.GetComponent<InputSystemUIInputModule>();
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UiActionsPath);
            if (asset == null)
            {
                Debug.LogWarning("[NRB] " + UiActionsPath + " missing; menus will lack keyboard/pad navigation.");
                return;
            }
            module.actionsAsset = asset;
            module.point = Ref(asset, "UI/Point");
            module.leftClick = Ref(asset, "UI/Click");
            module.rightClick = Ref(asset, "UI/RightClick");
            module.middleClick = Ref(asset, "UI/MiddleClick");
            module.scrollWheel = Ref(asset, "UI/ScrollWheel");
            module.move = Ref(asset, "UI/Navigate");
            module.submit = Ref(asset, "UI/Submit");
            module.cancel = Ref(asset, "UI/Cancel");
            module.trackedDevicePosition = Ref(asset, "UI/TrackedDevicePosition");
            module.trackedDeviceOrientation = Ref(asset, "UI/TrackedDeviceOrientation");
        }

        private const string UiActionsPath = "Assets/InputSystem_Actions.inputactions";

        private static InputActionReference Ref(InputActionAsset asset, string path)
        {
            var action = asset.FindAction(path);
            if (action == null) return null;
            // The importer stores a reference sub-asset per action; reuse it so the scene points at the asset.
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(UiActionsPath))
                if (sub is InputActionReference r && r.action != null && r.action.id == action.id) return r;
            return InputActionReference.Create(action);
        }
    }
}
