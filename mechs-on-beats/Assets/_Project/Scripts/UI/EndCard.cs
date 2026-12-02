using System.Collections;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The demo's last screen (developer 2026-12-02): the screen fades to black, then "THANK YOU FOR PLAYING THIS DEMO"
    /// (the title cards' style: bold cyan, magenta bar) and a pulsing "Press any key to continue" that appears once the
    /// player could have read it. Built in code on its own overlay canvas; <see cref="Play"/> returns after the key.
    /// </summary>
    public class EndCard : MonoBehaviour
    {
        [SerializeField] private string message = "THANK YOU FOR PLAYING THIS DEMO";
        [SerializeField] private string continueText = "Press any key to continue";
        [SerializeField] private float fadeToBlack = 1.6f;
        [SerializeField] private float textFadeIn = 0.8f;
        [Tooltip("Seconds after the message before the prompt shows (and a key counts).")]
        [SerializeField] private float promptDelay = 1.2f;
        [SerializeField] private Color messageColor = new Color(0.62f, 0.96f, 1f);
        [SerializeField] private Color barColor = new Color(1f, 0.17f, 0.84f);
        [SerializeField] private int fontSize = 56;

        private CanvasGroup black, text, prompt;

        /// <summary>Fades to black, shows the message and waits for any key.</summary>
        public IEnumerator Play()
        {
            Build();
            yield return Fade(black, fadeToBlack);
            yield return Fade(text, textFadeIn);
            for (float t = 0f; t < promptDelay; t += Time.unscaledDeltaTime) yield return null;
            while (!SongStarter.AnyInputThisFrame())
            {
                prompt.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
                yield return null;
            }
        }

        private static IEnumerator Fade(CanvasGroup group, float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / time;
                yield return null;
            }
            group.alpha = 1f;
        }

        private void Build()
        {
            var canvasGo = new GameObject("EndCardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210; // over everything in the stage, under the scene fader
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = Child("Black", canvasGo.transform);
            black = bg.gameObject.AddComponent<CanvasGroup>();
            black.alpha = 0f;
            var image = bg.gameObject.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            Stretch(bg);

            var textRoot = Child("Message", canvasGo.transform);
            text = textRoot.gameObject.AddComponent<CanvasGroup>();
            text.alpha = 0f;
            Stretch(textRoot);
            Label(textRoot, message, fontSize, FontStyle.Bold, messageColor, new Vector2(0f, 30f), new Vector2(1800f, 90f));
            var bar = Child("Bar", textRoot).gameObject.AddComponent<Image>();
            bar.color = barColor;
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(520f, 6f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, -24f);

            var promptRoot = Child("Prompt", textRoot);
            prompt = promptRoot.gameObject.AddComponent<CanvasGroup>();
            prompt.alpha = 0f;
            Stretch(promptRoot);
            Label(promptRoot, continueText, 28, FontStyle.Normal, Color.white, new Vector2(0f, -110f), new Vector2(1200f, 50f));
        }

        private static void Label(Transform parent, string content, int size, FontStyle style, Color color, Vector2 position, Vector2 box)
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
