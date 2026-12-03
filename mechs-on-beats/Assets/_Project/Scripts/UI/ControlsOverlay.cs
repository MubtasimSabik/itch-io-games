using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The control map (developer 2026-12-03): a CONTROLS button in Options opens a screen with KEYBOARD | GAMEPAD tabs
    /// listing every action. Built at runtime by <see cref="OptionsPanel"/> (its buttons are copies of the panel's Back
    /// button, so they match the menu's style), so the menu scene and pause prefab stay untouched. Opens on the tab of
    /// the device in use.
    /// </summary>
    public class ControlsOverlay : MonoBehaviour
    {
        // Action, keyboard, gamepad (Xbox names). Keep in step with PlayerInputReader's bindings.
        private static readonly string[,] Rows =
        {
            { "Move", "A / D  or  ← / →", "Left stick / D-pad" },
            { "Run", "Double-tap a direction", "Double-tap a direction" },
            { "Jump", "Space", "A" },
            { "Punch", "J", "X" },
            { "Kick", "K", "Y" },
            { "Guard: tap = parry, hold = block", "L", "B  or  RT" },
            { "Uppercut (in the air)", "W + J", "Up + X" },
            { "Dive stomp (in the air)", "S + J", "Down + X" },
            { "Flying kick (in the air)", "K", "Y" },
            { "Drop through a platform", "S + Space", "Down + A" },
            { "Next line (dialogue)", "J / Space / Enter", "A" },
            { "Pause", "Esc / P", "Start" },
        };

        private Button keyboardTab, gamepadTab, back;
        private Text actions, bindings;
        private bool showingGamepad;
        private Selectable returnTo;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Builds the overlay over <paramref name="canvas"/>; buttons are copies of <paramref name="buttonTemplate"/>.</summary>
        public static ControlsOverlay Build(Canvas canvas, Button buttonTemplate)
        {
            var root = new GameObject("ControlsOverlay", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.94f);

            var overlay = root.AddComponent<ControlsOverlay>();
            var title = Label(rt, "CONTROLS", 52, FontStyle.Bold, new Color(0.62f, 0.96f, 1f), TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0f, 330f), new Vector2(900f, 70f));

            overlay.keyboardTab = Copy(buttonTemplate, rt, "KEYBOARD", new Vector2(-170f, 240f));
            overlay.gamepadTab = Copy(buttonTemplate, rt, "GAMEPAD", new Vector2(170f, 240f));
            overlay.back = Copy(buttonTemplate, rt, "BACK", new Vector2(0f, -340f));
            overlay.keyboardTab.onClick.AddListener(() => overlay.ShowTab(false));
            overlay.gamepadTab.onClick.AddListener(() => overlay.ShowTab(true));
            overlay.back.onClick.AddListener(overlay.Close);

            overlay.actions = Label(rt, "", 30, FontStyle.Normal, new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperRight);
            Place(overlay.actions.rectTransform, new Vector2(-230f, -40f), new Vector2(520f, 500f));
            overlay.bindings = Label(rt, "", 30, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            Place(overlay.bindings.rectTransform, new Vector2(250f, -40f), new Vector2(440f, 500f));
            overlay.actions.lineSpacing = overlay.bindings.lineSpacing = 1.15f;

            // Keyboard/pad navigation: tabs left-right, down to Back.
            Link(overlay.keyboardTab, right: overlay.gamepadTab, down: overlay.back);
            Link(overlay.gamepadTab, left: overlay.keyboardTab, down: overlay.back);
            Link(overlay.back, up: overlay.keyboardTab);

            root.SetActive(false);
            return overlay;
        }

        public void Open(Selectable returnFocusTo)
        {
            returnTo = returnFocusTo;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            ShowTab(ControlGlyphs.UsingGamepad);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject((showingGamepad ? gamepadTab : keyboardTab).gameObject);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (EventSystem.current != null && returnTo != null) EventSystem.current.SetSelectedGameObject(returnTo.gameObject);
        }

        private void ShowTab(bool gamepad)
        {
            showingGamepad = gamepad;
            SetText(keyboardTab, gamepad ? "KEYBOARD" : "> KEYBOARD <");
            SetText(gamepadTab, gamepad ? "> GAMEPAD <" : "GAMEPAD");
            var a = new System.Text.StringBuilder();
            var b = new System.Text.StringBuilder();
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                a.AppendLine(Rows[i, 0]);
                // Keys in cyan; pad face buttons as [A] [B] [X] [Y] in their own colours.
                b.AppendLine(gamepad ? ControlGlyphs.Buttons(Rows[i, 2]) : "<color=#00F0FF>" + Rows[i, 1] + "</color>");
            }
            actions.text = a.ToString();
            bindings.text = b.ToString();
        }

        private static Button Copy(Button template, RectTransform parent, string text, Vector2 position)
        {
            var go = Instantiate(template.gameObject, parent);
            go.name = text;
            var button = go.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            // Out of any layout group the template sat in: place it ourselves.
            var layout = go.GetComponent<LayoutElement>();
            if (layout != null) layout.ignoreLayout = true;
            var brt = (RectTransform)go.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = position;
            if (brt.sizeDelta.x < 200f) brt.sizeDelta = new Vector2(300f, Mathf.Max(brt.sizeDelta.y, 60f));
            SetText(button, text);
            return button;
        }

        private static void SetText(Button button, string text)
        {
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null) label.text = text;
        }

        private static void Link(Selectable s, Selectable left = null, Selectable right = null, Selectable up = null, Selectable down = null)
        {
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
            s.navigation = nav;
        }

        private static Text Label(RectTransform parent, string content, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = content;
            return t;
        }

        private static void Place(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
