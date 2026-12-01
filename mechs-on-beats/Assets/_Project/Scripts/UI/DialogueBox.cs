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
        [Tooltip("Characters typed per second.")]
        [SerializeField] private float typeSpeed = 45f;
        [Tooltip("Portrait height in reference pixels (1920x1080). How much hides behind the box is the portrait's Y position.")]
        [SerializeField] private float portraitHeight = 340f;
        [SerializeField] private float maxPortraitWidth = 520f;

        private string fullText = "";
        private float typed;

        public bool IsTyping => typed < fullText.Length;
        public bool Visible => root.activeSelf;

        private void Awake() => root.SetActive(false);

        public void Show(DialogueSequence.Line line)
        {
            root.SetActive(true);
            var speaker = line.speaker;
            bool left = speaker == null || speaker.IsPlayer;
            Color color = speaker != null ? speaker.Color : Color.white;

            leftPortrait.gameObject.SetActive(left && speaker != null && speaker.Portrait != null);
            rightPortrait.gameObject.SetActive(!left && speaker != null && speaker.Portrait != null);
            var portrait = left ? leftPortrait : rightPortrait;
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

        /// <summary>Finish typing the current line at once.</summary>
        public void Complete()
        {
            typed = fullText.Length;
            body.text = fullText;
        }

        public void Hide() => root.SetActive(false);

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
                p.y = 40f + Mathf.Sin(Time.unscaledTime * 6f) * 5f;
                rt.anchoredPosition = p;
            }
        }
    }
}
