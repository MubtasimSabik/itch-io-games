using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The tutorial's instruction banner at the top of the screen (developer design: prompts on top, no tick marks).
    /// Show(text) fades it in, Hide() fades it out; unscaled time. Text is rich text, so keys can be coloured.
    /// </summary>
    public class TutorialPrompt : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text label;
        [SerializeField] private float fadeTime = 0.25f;

        private float target;

        public bool Visible => target > 0f;

        private void Awake()
        {
            group.alpha = 0f;
            target = 0f;
        }

        // The text as written (keyboard keys); shown translated for the device in use, redrawn when it changes.
        private string raw;
        private int glyphVersion = -1;

        public void Show(string text)
        {
            raw = text;
            glyphVersion = ControlGlyphs.Version;
            label.text = ControlGlyphs.ForDevice(text);
            target = 1f;
        }

        public void Hide() => target = 0f;

        private void Update()
        {
            if (raw != null && glyphVersion != ControlGlyphs.Version)
            {
                glyphVersion = ControlGlyphs.Version;
                label.text = ControlGlyphs.ForDevice(raw);
            }
            float step = fadeTime > 0f ? Time.unscaledDeltaTime / fadeTime : 1f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, step);
        }
    }
}
