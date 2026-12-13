using NeonRhythmBrawl.Story;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Traditional dialogue box: a portrait standing on the box's top edge (the player's at the top-left, everyone
    /// else's at the top-right), a name plate beside it, and text that types out. The border and name take the
    /// speaker's colour. Runs on unscaled time. Driven by cutscenes: Show(line), then IsTyping / Complete().
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Outline border;
        [SerializeField] private Text body;
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;
        [SerializeField] private RectTransform leftName;
        [SerializeField] private RectTransform rightName;
        [SerializeField] private Text leftNameText;
        [SerializeField] private Text rightNameText;
        [SerializeField] private Graphic continueArrow;
        [Tooltip("Key shown where the continue arrow sits, as a small key cap (any advance key still works). " +
                 "Empty = the original diamond arrow.")]
        [SerializeField] private string continueKey = "J";
        [SerializeField] private float continueKeySize = 40f;
        [Tooltip("Characters typed per second.")]
        [SerializeField] private float typeSpeed = 45f;
        [Tooltip("Portrait height in reference pixels (1920x1080). How much hides behind the box is the portrait's Y position.")]
        [SerializeField] private float portraitHeight = 340f;
        [SerializeField] private float maxPortraitWidth = 520f;

        [Header("Sides")]
        [Tooltip("Kruft's lines sit in the bottom-left corner, everyone else's in the bottom-right. " +
                 "Off = the box stays where the prefab puts it.")]
        [SerializeField] private bool sideBySpeaker = true;
        [Tooltip("Gap between the box and the screen edge, in reference pixels (1920x1080).")]
        [SerializeField] private float sideMargin = 40f;

        private string fullText = "";
        private float typed;

        public bool IsTyping => typed < fullText.Length;
        public bool Visible => root.activeSelf;

        private float continueBaseY;
        private RectTransform box;
        private Vector2 boxHome, leftPortraitHome, rightPortraitHome;

        private void Awake()
        {
            // The box is the Outline's object; remember the prefab layout so the side moves are offsets from it.
            box = border != null ? border.transform as RectTransform : null;
            if (box != null) boxHome = box.anchoredPosition;
            leftPortraitHome = leftPortrait.rectTransform.anchoredPosition;
            rightPortraitHome = rightPortrait.rectTransform.anchoredPosition;
            BuildContinueKey();
            if (continueArrow != null) continueBaseY = continueArrow.rectTransform.anchoredPosition.y;
            root.SetActive(false);
        }

        /// <summary>
        /// Swaps the diamond arrow for a key cap showing <see cref="continueKey"/> at the same spot, so players see
        /// which key advances. Built here rather than in the prefab so the hand-made box layout stays untouched.
        /// </summary>
        // The key cap's label: the keyboard key, or the pad's A when the gamepad is in use.
        private Text continueKeyText;
        private int keyGlyphVersion = -1;

        private void LateUpdate()
        {
            if (continueKeyText == null || keyGlyphVersion == ControlGlyphs.Version) return;
            keyGlyphVersion = ControlGlyphs.Version;
            continueKeyText.text = ControlGlyphs.UsingGamepad ? "A" : continueKey;
        }

        private void BuildContinueKey()
        {
            if (string.IsNullOrEmpty(continueKey) || continueArrow == null) return;
            var arrow = continueArrow.rectTransform;
            var cap = new GameObject("ContinueKey", typeof(RectTransform), typeof(Image), typeof(Outline));
            var rt = (RectTransform)cap.transform;
            rt.SetParent(arrow.parent, false);
            rt.anchorMin = arrow.anchorMin;
            rt.anchorMax = arrow.anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * continueKeySize;
            rt.anchoredPosition = arrow.anchoredPosition;
            var plate = cap.GetComponent<Image>();
            plate.color = new Color(0.06f, 0.05f, 0.14f, 1f); // opaque: the outline draws behind it
            plate.raycastTarget = false;
            var outline = cap.GetComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(2f, -2f);

            var label = new GameObject("Key", typeof(RectTransform), typeof(Text));
            var lrt = (RectTransform)label.transform;
            lrt.SetParent(rt, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = body.font;
            text.fontSize = Mathf.RoundToInt(continueKeySize * 0.62f);
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = continueKey;
            continueKeyText = text;

            arrow.gameObject.SetActive(false);
            continueArrow = plate;
        }

        public void Show(DialogueSequence.Line line)
        {
            root.SetActive(true);
            Core.DialogueSignal.OnScreen = true;
            var speaker = line.speaker;
            bool left = speaker == null || speaker.IsPlayer;
            Color color = speaker != null ? speaker.Color : Color.white;

            leftPortrait.gameObject.SetActive(left && speaker != null && speaker.Portrait != null);
            rightPortrait.gameObject.SetActive(!left && speaker != null && speaker.Portrait != null);
            var portrait = left ? leftPortrait : rightPortrait;
            PlaceOnSide(left);
            if (speaker != null && speaker.Portrait != null)
            {
                portrait.sprite = speaker.Portrait;
                portrait.preserveAspect = true;
                // Fit the rect to the picture (fixed height, width from its aspect) so its bottom edge is the
                // image's bottom edge and the box always hides the same amount of the bust.
                var r = speaker.Portrait.rect;
                float h = portraitHeight;
                portrait.rectTransform.sizeDelta = new Vector2(Mathf.Min(h * r.width / r.height, maxPortraitWidth), h);
            }

            leftName.gameObject.SetActive(left);
            rightName.gameObject.SetActive(!left);
            var nameText = left ? leftNameText : rightNameText;
            nameText.text = speaker != null ? speaker.DisplayName : "";
            nameText.color = color;
            border.effectColor = color;

            fullText = line.text ?? "";
            typed = 0f;
            body.text = "";
            continueArrow.gameObject.SetActive(false);
        }

        /// <summary>
        /// Slides the box into the bottom-left (Kruft) or bottom-right (others) corner; the speaker's portrait moves by
        /// the same amount so it stays on its corner of the box. Name plates and the key cap are children of the box.
        /// </summary>
        private void PlaceOnSide(bool left)
        {
            if (!sideBySpeaker || box == null || !(box.parent is RectTransform area)) return;
            float halfArea = area.rect.width * 0.5f;
            float width = box.rect.width;
            float homeCentre = boxHome.x + (0.5f - box.pivot.x) * width;
            float targetCentre = left ? -halfArea + sideMargin + width * 0.5f : halfArea - sideMargin - width * 0.5f;
            float dx = targetCentre - homeCentre;
            box.anchoredPosition = boxHome + new Vector2(dx, 0f);
            leftPortrait.rectTransform.anchoredPosition = leftPortraitHome + new Vector2(left ? dx : 0f, 0f);
            rightPortrait.rectTransform.anchoredPosition = rightPortraitHome + new Vector2(left ? 0f : dx, 0f);
        }

        /// <summary>Finish typing the current line at once.</summary>
        public void Complete()
        {
            typed = fullText.Length;
            body.text = fullText;
        }

        public void Hide()
        {
            root.SetActive(false);
            Core.DialogueSignal.OnScreen = false;
        }

        private void OnDisable() => Core.DialogueSignal.OnScreen = false;

        private void Update()
        {
            if (!root.activeSelf) return;
            if (IsTyping)
            {
                int before = (int)typed;
                typed = Mathf.Min(fullText.Length, typed + typeSpeed * Time.unscaledDeltaTime);
                if ((int)typed != before) body.text = fullText.Substring(0, (int)typed);
            }
            bool done = !IsTyping;
            continueArrow.gameObject.SetActive(done);
            if (done)
            {
                // Gentle bob so it reads as "press to continue".
                var rt = continueArrow.rectTransform;
                var p = rt.anchoredPosition;
                p.y = continueBaseY + Mathf.Sin(Time.unscaledTime * 6f) * 5f;
                rt.anchoredPosition = p;
            }
        }
    }
}
