using NeonRhythmBrawl.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The player's stamina: a thin pale-yellow bar (80% of the health bar's width, 14 px tall, a 2 px steel frame like the health bar's) built in code just under the health bar (a child of it, so it fades in
    /// and out with it, e.g. in the tutorial), easing on unscaled time, flashing red when an action is refused for
    /// lack of stamina. Added by PlayerHealthHUD; no prefab changes.
    /// </summary>
    public class StaminaBar : MonoBehaviour
    {
        // Pale yellow.
        private static readonly Color Fill = new Color(1f, 0.94f, 0.62f, 1f);
        private static readonly Color Empty = new Color(1f, 0.25f, 0.3f, 1f);
        // The health bar's frame and inset colours.
        private static readonly Color FrameColor = new Color32(0x8C, 0x96, 0xA3, 0xFF);
        private static readonly Color InsetColor = new Color32(0x26, 0x2B, 0x33, 0xFF);
        /// <summary>Fraction of the health bar's width (was 0.6).</summary>
        private const float Width = 0.8f;
        private const float Height = 14f;
        private const float Border = 2f;

        private PlayerController player;
        private RectTransform fill;
        private Image fillImage;
        private float shown = 1f;

        /// <summary>Builds the bar under <paramref name="healthBar"/> for <paramref name="owner"/>.</summary>
        public static StaminaBar Create(RectTransform healthBar, PlayerController owner)
        {
            var root = new GameObject("StaminaBar", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(healthBar, false);
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(Width, 0f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(0f, -8f);
            root.sizeDelta = new Vector2(0f, Height);

            // Steel frame around a dark inset, like the health bar (wider, with a border).
            var frame = root.gameObject.AddComponent<Image>();
            frame.color = FrameColor;
            frame.raycastTarget = false;

            var insetGo = new GameObject("Inset", typeof(RectTransform));
            var inset = insetGo.GetComponent<RectTransform>();
            inset.SetParent(root, false);
            inset.anchorMin = Vector2.zero;
            inset.anchorMax = Vector2.one;
            inset.offsetMin = new Vector2(Border, Border);
            inset.offsetMax = new Vector2(-Border, -Border);
            var back = insetGo.AddComponent<Image>();
            back.color = InsetColor;
            back.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.SetParent(inset, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            var image = fillGo.AddComponent<Image>();
            image.color = Fill;
            image.raycastTarget = false;

            var bar = root.gameObject.AddComponent<StaminaBar>();
            bar.player = owner;
            bar.fill = fillRect;
            bar.fillImage = image;
            return bar;
        }

        private CanvasGroup group;

        private void Update()
        {
            if (player == null || player.Stamina == null) return;
            // Hidden where stamina doesn't apply (the tutorial).
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = player.UsesStamina ? 1f : 0f;
            if (!player.UsesStamina) return;
            float target = player.Stamina.Normalized;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 2.5f);
            // Only when it moved: writing the scale every frame re-batches the HUD canvas.
            float width = Mathf.Max(0.0001f, shown);
            if (fill.localScale.x != width) fill.localScale = new Vector3(width, 1f, 1f);
            // Refused an action: flash red for a moment.
            float since = Time.unscaledTime - player.StaminaRefusedAt;
            fillImage.color = since < 0.35f ? Color.Lerp(Empty, Fill, since / 0.35f) : Fill;
        }
    }
}
