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

        public void Show(string text)
        {
            label.text = text;
            target = 1f;
        }

        public void Hide() => target = 0f;

        private void Update()
        {
            float step = fadeTime > 0f ? Time.unscaledDeltaTime / fadeTime : 1f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, step);
        }
    }
}
