using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The control map (developer's layout, 2026-12-03: "a page like this, no more, no less"): a keyboard and a gamepad
    /// icon over two columns, six rows (Movement, Punch, Kick, Block, Parry, Jump). Opened from Options → CONTROLS; closed
    /// by Back (Esc / pad B, through OptionsPanel.Close) or a click anywhere. Built at runtime by <see cref="OptionsPanel"/>;
    /// the icons are Resources/ControlIcons (drawn by Tools/draw_control_icons.py).
    /// </summary>
    public class ControlsOverlay : MonoBehaviour
    {
        private static readonly string[,] Rows =
        {
            { "Movement", "← A D →", "← LS →" },
            { "Punch", "J", "X" },
            { "Kick", "K", "Y" },
            { "Block", "Hold L", "Hold B or RT" },
            { "Parry", "Tap L", "Tap B or RT" },
            { "Jump", "Space", "A" },
        };

        private const float LabelX = -380f, KeyboardX = 0f, GamepadX = 380f;
        private const int TextSize = 52;
        private static readonly Color Ink = new Color(0.91f, 0.93f, 0.97f);

        private Button closeArea;
        private Selectable returnTo;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Builds the page over <paramref name="canvas"/> (the button template is no longer used).</summary>
        public static ControlsOverlay Build(Canvas canvas, Button buttonTemplate)
        {
            var root = new GameObject("ControlsOverlay", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(canvas.transform, false);
            Stretch(rt);
            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.12f, 0.97f);

            var overlay = root.AddComponent<ControlsOverlay>();
            // A click anywhere closes it; it also holds the selection so a pad press can't reach Options behind it.
            overlay.closeArea = root.AddComponent<Button>();
            overlay.closeArea.transition = Selectable.Transition.None;
            overlay.closeArea.navigation = new Navigation { mode = Navigation.Mode.None };
            overlay.closeArea.onClick.AddListener(overlay.Close);

            Icon(rt, "ControlIcons/keyboard", new Vector2(KeyboardX, 325f), new Vector2(205f, 120f)); // 256x150 source
            Icon(rt, "ControlIcons/gamepad", new Vector2(GamepadX, 325f), Vector2.zero); // the developer's picture, sized from its aspect
            Label(rt, "Keyboard", new Vector2(KeyboardX, 205f));
            Label(rt, "Gamepad", new Vector2(GamepadX, 205f));

            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                float y = 100f - i * 92f;
                Label(rt, Rows[i, 0], new Vector2(LabelX, y));
                Label(rt, Rows[i, 1], new Vector2(KeyboardX, y));
                Label(rt, Rows[i, 2], new Vector2(GamepadX, y));
            }

            root.SetActive(false);
            return overlay;
        }

        public void Open(Selectable returnFocusTo)
        {
            returnTo = returnFocusTo;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            MenuSelect.Select(closeArea.gameObject);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (returnTo != null) MenuSelect.Select(returnTo.gameObject);
        }

        private static void Icon(RectTransform parent, string resource, Vector2 position, Vector2 size)
        {
            var texture = Resources.Load<Texture2D>(resource);
            if (texture == null) return;
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            // Zero size: fit 210 x 130 keeping the picture's own proportions.
            if (size == Vector2.zero)
            {
                float aspect = texture.width / (float)texture.height;
                size = aspect >= 210f / 130f ? new Vector2(210f, 210f / aspect) : new Vector2(130f * aspect, 130f);
            }
            Place(image.rectTransform, position, size);
        }

        private static void Label(RectTransform parent, string content, Vector2 position)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = TextSize;
            t.color = Ink;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = content;
            Place(t.rectTransform, position, new Vector2(360f, 80f));
        }

        private static void Place(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
