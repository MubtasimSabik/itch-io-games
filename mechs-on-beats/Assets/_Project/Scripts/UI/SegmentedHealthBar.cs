using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Segmented health bar: a steel frame holding N neon segments that fill left to right. Damage drains
    /// smoothly (unscaled time, so it keeps moving through hit-stop) and segments can be partly full.
    /// Segments are generated at runtime from <see cref="segments"/>, so the count is tunable live.
    /// </summary>
    public class SegmentedHealthBar : MonoBehaviour
    {
        [SerializeField] private RectTransform segmentRoot;
        [SerializeField, Min(1)] private int segments = 7;
        [SerializeField] private float gap = 6f;
        [SerializeField] private Color fillColor = new Color(0.22f, 1f, 0.32f);
        [SerializeField] private Color emptyColor = new Color(0.07f, 0.12f, 0.09f, 0.9f);
        [Tooltip("Displayed health catches up with real health at this many max-healths per second.")]
        [SerializeField] private float drainSpeed = 1.5f;

        private Image[] backs = new Image[0];
        private RectTransform[] fills = new RectTransform[0];
        private Image[] fillImages = new Image[0];
        private int builtSegments;
        private float target = 1f;
        private float shown = 1f;
        // The fill last laid out; NaN forces a layout (after a rebuild).
        private float laidOut = float.NaN;

        public int Segments
        {
            get => segments;
            set { segments = Mathf.Max(1, value); }
        }

        public void SetColors(Color fill, Color empty)
        {
            fillColor = fill;
            emptyColor = empty;
            foreach (var img in fillImages) img.color = fillColor;
            foreach (var img in backs) img.color = emptyColor;
        }

        /// <summary>Health as a fraction 0..1. <paramref name="instant"/> skips the drain (e.g. new target).</summary>
        public void SetNormalized(float value, bool instant = false)
        {
            target = Mathf.Clamp01(value);
            if (instant) shown = target;
        }

        private void Awake() => Build();

        private void Update()
        {
            if (builtSegments != segments) Build();
            // Drain down smoothly; heal up instantly so pickups read clearly.
            shown = shown > target ? Mathf.MoveTowards(shown, target, drainSpeed * Time.unscaledDeltaTime) : target;
            Refresh();
        }

        private void Build()
        {
            for (int i = segmentRoot.childCount - 1; i >= 0; i--) Destroy(segmentRoot.GetChild(i).gameObject);

            backs = new Image[segments];
            fills = new RectTransform[segments];
            fillImages = new Image[segments];
            float width = segmentRoot.rect.width;
            float segWidth = (width - gap * (segments - 1)) / segments;

            for (int i = 0; i < segments; i++)
            {
                var back = new GameObject("Segment" + (i + 1), typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)back.transform;
                rt.SetParent(segmentRoot, false);
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(segWidth, 0f);
                rt.anchoredPosition = new Vector2(i * (segWidth + gap), 0f);
                backs[i] = back.GetComponent<Image>();
                backs[i].color = emptyColor;

                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                var frt = (RectTransform)fill.transform;
                frt.SetParent(rt, false);
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = frt.offsetMax = Vector2.zero;
                fills[i] = frt;
                fillImages[i] = fill.GetComponent<Image>();
                fillImages[i].color = fillColor;
            }
            builtSegments = segments;
            laidOut = float.NaN;
            Refresh();
        }

        private void Refresh()
        {
            // A full bar sits still most of the time: don't dirty the canvas when nothing moved.
            if (shown == laidOut) return;
            laidOut = shown;
            float perSegment = 1f / segments;
            for (int i = 0; i < fills.Length; i++)
            {
                float amount = Mathf.Clamp01((shown - i * perSegment) / perSegment);
                fills[i].anchorMax = new Vector2(amount, 1f);
            }
        }
    }
}
