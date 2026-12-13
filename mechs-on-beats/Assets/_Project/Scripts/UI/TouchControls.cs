using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Player;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The on-screen gamepad for phones and tablets: a left stick and A/B/X/Y in a diamond on the right (plus a pause
    /// button), drawn with the Input System's OnScreenStick / OnScreenButton. They drive a virtual gamepad, so the game
    /// reads them exactly like an Xbox pad: A jump, X punch, Y kick, B guard (tap = parry, hold = block), Start pause,
    /// and a double push of the stick runs. Added at runtime to every scene with a player when the game runs on a
    /// mobile device (or <see cref="TouchControlsSettings.showOnDesktop"/>); tuning in Resources/TouchControlsSettings.
    /// Hidden while the game is paused (the pause menu is tapped directly).
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        // Above the dialogue box (60) so its buttons stay tappable mid-talk; below the pause menu (100) and cards.
        private const int SortingOrder = 70;

        private static Sprite disc, ring;
        private CanvasGroup group;
        // Everything but A, faded while a dialogue box is up.
        private readonly System.Collections.Generic.List<CanvasGroup> fadeInDialogue = new System.Collections.Generic.List<CanvasGroup>();
        private float dialogueFade = 1f, dialogueFadeTarget = 0.2f;

        // SubsystemRegistration also runs when Play mode starts without a domain reload, so unhook first.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            disc = ring = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // The scene Play mode (or the game) starts in loads before the hook above exists.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FirstScene() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (FindFirstObjectByType<TouchControls>() != null) return;
            var settings = Resources.Load<TouchControlsSettings>("TouchControlsSettings");
            if (settings == null) settings = ScriptableObject.CreateInstance<TouchControlsSettings>();
            if (!Application.isMobilePlatform && !settings.showOnDesktop) return;
            if (FindFirstObjectByType<PlayerController>() == null) return; // menus are tapped directly
            var go = new GameObject("TouchControls");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<TouchControls>().Build(settings);
            var reader = FindFirstObjectByType<PlayerInputReader>();
            if (reader != null)
            {
                reader.TouchRunWindow = settings.runTapWindow;
                reader.TouchRunLevel = settings.runTapLevel;
            }
            ControlGlyphs.UseGamepad(); // prompts name the pad's buttons, which these are
        }

        private void Update()
        {
            bool hidden = GamePause.IsPaused;
            group.alpha = hidden ? 0f : 1f;
            group.blocksRaycasts = !hidden;

            float target = DialogueSignal.OnScreen ? dialogueFadeTarget : 1f;
            if (Mathf.Approximately(dialogueFade, target)) return;
            dialogueFade = Mathf.MoveTowards(dialogueFade, target, Time.unscaledDeltaTime * 4f);
            foreach (var g in fadeInDialogue) g.alpha = dialogueFade;
        }

        private void Build(TouchControlsSettings s)
        {
            if (disc == null) disc = MakeCircle(false);
            if (ring == null) ring = MakeCircle(true);
            dialogueFadeTarget = s.dialogueFade;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();

            // Stick: a ring with a knob; the knob is the OnScreenStick and moves under the thumb.
            var stick = Child("Stick", transform, new Vector2(0f, 0f), s.stickOffset, Vector2.one * s.stickBaseSize);
            var baseRing = AddImage(stick.gameObject, ring, s.frameColor, false);
            fadeInDialogue.Add(stick.gameObject.AddComponent<CanvasGroup>());
            var knobRect = Child("Knob", stick, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * s.stickKnobSize);
            knobRect.gameObject.SetActive(false); // wire the control before it enables
            var knob = AddImage(knobRect.gameObject, disc, s.frameColor, true);
            var onScreenStick = knobRect.gameObject.AddComponent<OnScreenStick>();
            onScreenStick.controlPath = "<Gamepad>/leftStick";
            onScreenStick.movementRange = s.stickRange;
            onScreenStick.behaviour = OnScreenStick.Behaviour.ExactPositionWithDynamicOrigin;
            onScreenStick.dynamicOriginRange = s.stickGrabRange;
            knobRect.gameObject.AddComponent<TouchPressFeedback>().Init(s.idleOpacity, s.pressedOpacity, knob, baseRing);
            knobRect.gameObject.SetActive(true);

            // Face buttons in a pad's diamond.
            var cluster = Child("Buttons", transform, new Vector2(1f, 0f), new Vector2(-s.buttonsOffset.x, s.buttonsOffset.y),
                Vector2.one * (s.buttonSpread * 2f + s.buttonSize));
            float d = s.buttonSpread;
            FaceButton(cluster, "A", "<Gamepad>/buttonSouth", s.buttonA, new Vector2(0f, -d), s);
            fadeInDialogue.Add(FaceButton(cluster, "B", "<Gamepad>/buttonEast", s.buttonB, new Vector2(d, 0f), s));
            fadeInDialogue.Add(FaceButton(cluster, "X", "<Gamepad>/buttonWest", s.buttonX, new Vector2(-d, 0f), s));
            fadeInDialogue.Add(FaceButton(cluster, "Y", "<Gamepad>/buttonNorth", s.buttonY, new Vector2(0f, d), s));

            var pause = Child("Pause", transform, new Vector2(1f, 1f), new Vector2(-s.pauseOffset.x, -s.pauseOffset.y),
                Vector2.one * s.pauseSize);
            Control(pause, "II", "<Gamepad>/start", s.frameColor, s, 40);
            fadeInDialogue.Add(pause.gameObject.AddComponent<CanvasGroup>());
        }

        private static CanvasGroup FaceButton(Transform cluster, string label, string path, Color color, Vector2 position,
            TouchControlsSettings s)
        {
            var rect = Child("Button_" + label, cluster, new Vector2(0.5f, 0.5f), position, Vector2.one * s.buttonSize);
            Control(rect, label, path, color, s, 64);
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        private static void Control(RectTransform rect, string label, string path, Color color, TouchControlsSettings s,
            int fontSize)
        {
            rect.gameObject.SetActive(false); // wire the control before it enables
            var face = AddImage(rect.gameObject, disc, color, true);
            var rim = AddImage(Child("Rim", rect, new Vector2(0.5f, 0.5f), Vector2.zero, rect.sizeDelta).gameObject, ring,
                Color.white, false);
            var text = Child("Label", rect, new Vector2(0.5f, 0.5f), Vector2.zero, rect.sizeDelta).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            text.raycastTarget = false;
            var button = rect.gameObject.AddComponent<OnScreenButton>();
            button.controlPath = path;
            rect.gameObject.AddComponent<TouchPressFeedback>().Init(s.idleOpacity, s.pressedOpacity, face, rim, text);
            rect.gameObject.SetActive(true);
        }

        private static Image AddImage(GameObject go, Sprite sprite, Color color, bool raycast)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static RectTransform Child(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A white anti-aliased disc, or a ring (outline only), drawn once.</summary>
        private static Sprite MakeCircle(bool outline)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float r = size * 0.5f - 2f, thickness = 7f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                float a = Mathf.Clamp01(r - dist + 0.5f);
                if (outline) a *= Mathf.Clamp01(dist - (r - thickness) + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
