using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The Gauntlet's death screen: the screen dims, "TRY AGAIN?" in the title cards' style and
    /// two choices, TRY AGAIN and MAIN MENU. Keyboard (W/S, arrows, A/D), pad (stick, d-pad), mouse or touch to pick;
    /// Space / Enter / J / pad A, a click or a tap to confirm. Built in code on its own overlay canvas, unscaled time.
    /// <see cref="Play"/> returns once a choice is made; read <see cref="Retry"/>.
    /// </summary>
    public class RetryCard : MonoBehaviour
    {
        [SerializeField] private string title = "TRY AGAIN?";
        [SerializeField] private string retryText = "TRY AGAIN";
        [SerializeField] private string menuText = "MAIN MENU";
        [SerializeField] private float fadeIn = 0.6f;
        [Tooltip("Seconds before input counts (so a button mashed while dying doesn't pick for the player).")]
        [SerializeField] private float inputDelay = 0.5f;
        [SerializeField] private Color titleColor = new Color(0.62f, 0.96f, 1f);
        [SerializeField] private Color accent = new Color(1f, 0.17f, 0.84f);
        [SerializeField] private Color plateColor = new Color(0.08f, 0.07f, 0.18f, 1f);
        [SerializeField] private Color plateLit = new Color(0.07f, 0.27f, 0.36f, 1f);
        [SerializeField] private Color neon = new Color(0f, 0.94f, 1f);

        /// <summary>True if the player chose TRY AGAIN, false for MAIN MENU.</summary>
        public bool Retry => selected == 0;

        private CanvasGroup group;
        private readonly Image[] plates = new Image[2];
        private readonly Outline[] borders = new Outline[2];
        private readonly Text[] labels = new Text[2];
        private int selected;
        private Canvas canvas;

        public IEnumerator Play()
        {
            Build();
            selected = 0;
            Refresh();
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / fadeIn;
                yield return null;
            }
            group.alpha = 1f;
            for (float t = fadeIn; t < inputDelay; t += Time.unscaledDeltaTime) yield return null;

            while (true)
            {
                int move = MoveInput();
                if (move != 0)
                {
                    selected = (selected + move + 2) % 2;
                    Refresh();
                }
                int hovered = HoveredOption();
                if (hovered >= 0 && hovered != selected && MouseMoved())
                {
                    selected = hovered;
                    Refresh();
                }
                if (MenuInput.AdvancePressed()) break;
                var pointer = Pointer.current; // mouse or touch
                if (pointer != null && pointer.press.wasPressedThisFrame && hovered >= 0)
                {
                    selected = hovered;
                    break;
                }
                yield return null;
            }
            Refresh();
        }

        private static int MoveInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame ||
                    kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) return -1;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) return 1;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame ||
                    pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame ||
                    pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) return 1;
            }
            return 0;
        }

        private static bool MouseMoved()
        {
            var mouse = Mouse.current;
            return mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0f;
        }

        private int HoveredOption()
        {
            var pointer = Pointer.current; // mouse or touch
            if (pointer == null) return -1;
            Vector2 point = pointer.position.ReadValue();
            for (int i = 0; i < plates.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(plates[i].rectTransform, point, null)) return i;
            return -1;
        }

        private void Refresh()
        {
            for (int i = 0; i < plates.Length; i++)
            {
                bool lit = i == selected;
                plates[i].color = lit ? plateLit : plateColor;
                borders[i].effectColor = lit ? accent : neon;
                labels[i].color = lit ? Color.white : neon;
                plates[i].rectTransform.localScale = Vector3.one * (lit ? 1.06f : 1f);
            }
        }

        private void Build()
        {
            if (canvas != null) return;
            var canvasGo = new GameObject("RetryCardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210; // over the stage, under the scene fader
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var root = Child("Root", canvasGo.transform);
            Stretch(root);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.7f);
            dim.raycastTarget = false;

            Label(root, title, 64, FontStyle.Bold, titleColor, new Vector2(0f, 140f), new Vector2(1400f, 100f));
            var bar = Child("Bar", root).gameObject.AddComponent<Image>();
            bar.color = accent;
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(420f, 6f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, 92f);

            string[] texts = { retryText, menuText };
            for (int i = 0; i < 2; i++)
            {
                var plate = Child("Option_" + i, root).gameObject.AddComponent<Image>();
                plate.raycastTarget = false;
                plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                plate.rectTransform.sizeDelta = new Vector2(380f, 76f);
                plate.rectTransform.anchoredPosition = new Vector2(0f, -10f - 100f * i);
                var outline = plate.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(2f, -2f);
                plates[i] = plate;
                borders[i] = outline;
                labels[i] = Label(plate.rectTransform, texts[i], 34, FontStyle.Bold, neon, Vector2.zero, new Vector2(380f, 76f));
            }
        }

        private static Text Label(Transform parent, string content, int size, FontStyle style, Color color, Vector2 position, Vector2 box)
        {
            var label = Child("Text", parent).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            label.text = content;
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box;
            rt.anchoredPosition = position;
            return label;
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
