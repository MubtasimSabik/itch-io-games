using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Chapter title shown when a story scene starts (developer design 2026-12-02): black screen, the title in the
    /// web loading screen's style (bold cyan, spaced capitals, a thin magenta bar under it) fades in, holds, then the
    /// whole card fades away to reveal the scene. Cutscenes wait for <see cref="Showing"/> to go false before they
    /// begin. Builds its own overlay canvas, so it only needs this component in the scene. Unscaled time.
    /// </summary>
    public class TitleCard : MonoBehaviour
    {
        [SerializeField] private string title = "THE WORKSHOP";
        [SerializeField] private Color background = Color.black;
        [SerializeField] private Color titleColor = new Color(0f, 0.94f, 1f);
        [SerializeField] private Color barColor = new Color(1f, 0.17f, 0.84f);
        [SerializeField] private int fontSize = 46;
        [Tooltip("Spaces put between the letters (the loading screen's letter spacing).")]
        [SerializeField, Range(0, 3)] private int letterSpacing = 0;

        [Header("Timing (seconds)")]
        [Tooltip("Black, before the title appears.")]
        [SerializeField] private float blackTime = 0.4f;
        [SerializeField] private float titleFadeIn = 0.6f;
        [SerializeField] private float holdTime = 1.8f;
        [Tooltip("The whole card fading away to reveal the scene.")]
        [SerializeField] private float fadeOut = 1.2f;

        /// <summary>True until the card has fully faded away.</summary>
        public bool Showing
        {
            get => showing;
            private set { showing = value; AnyShowing = value; }
        }
        private bool showing = true;

        /// <summary>The card has started fading away (the scene is being revealed). A stage drops the player in now.</summary>
        public bool Revealing => Showing && t >= blackTime + titleFadeIn + holdTime;

        /// <summary>A title card is on screen (other overlays, like the press-any-key prompt, wait for it).</summary>
        public static bool AnyShowing { get; private set; }

        private CanvasGroup card;
        private CanvasGroup titleGroup;
        private float t;

        private void Awake()
        {
            AnyShowing = true;
            Build();
        }

        private void OnDestroy() => AnyShowing = false;

        /// <summary>Gone at once (debug skips).</summary>
        public void Hide()
        {
            Showing = false;
            if (card != null) card.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!Showing) return;
            t += Time.unscaledDeltaTime;
            float titleStart = blackTime, holdEnd = blackTime + titleFadeIn + holdTime;
            titleGroup.alpha = titleFadeIn > 0f ? Mathf.Clamp01((t - titleStart) / titleFadeIn) : (t >= titleStart ? 1f : 0f);
            card.alpha = fadeOut > 0f ? 1f - Mathf.Clamp01((t - holdEnd) / fadeOut) : (t >= holdEnd ? 0f : 1f);
            if (t >= holdEnd + fadeOut) Hide();
        }

        private void Build()
        {
            var canvasGo = new GameObject("TitleCardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // over the HUD, dialogue and the press-any-key overlay
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            card = canvasGo.GetComponent<CanvasGroup>();
            card.blocksRaycasts = false;
            card.interactable = false;

            var bg = Child("Black", canvasGo.transform).gameObject.AddComponent<Image>();
            bg.color = background;
            bg.raycastTarget = false;
            Stretch(bg.rectTransform);

            var titleRoot = Child("Title", canvasGo.transform);
            titleGroup = titleRoot.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            Stretch(titleRoot);

            var label = Child("Text", titleRoot).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = titleColor;
            label.raycastTarget = false;
            label.text = Spaced(title, letterSpacing);
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(1600f, 90f);
            lrt.anchoredPosition = new Vector2(0f, 12f);

            var bar = Child("Bar", titleRoot).gameObject.AddComponent<Image>();
            bar.color = barColor;
            bar.raycastTarget = false;
            var brt = bar.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(420f, 6f);
            brt.anchoredPosition = new Vector2(0f, -40f);
        }

        private static string Spaced(string text, int spaces)
        {
            if (spaces <= 0 || string.IsNullOrEmpty(text)) return text;
            var gap = new string(' ', spaces);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (i > 0) sb.Append(gap);
                sb.Append(text[i]);
            }
            return sb.ToString();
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
