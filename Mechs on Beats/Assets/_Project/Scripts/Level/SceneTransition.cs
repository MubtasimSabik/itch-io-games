using System.Collections;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Moves between stage scenes so the cut doesn't show: the next scene can be <see cref="Preload"/>ed in the
    /// background (held just before activation), then <see cref="Go"/> fades to black and fades the music out (unscaled
    /// time, so hit-stop or pause can't stall it), swaps the scene and fades back in on the new scene's first frames.
    /// Lives on a DontDestroyOnLoad object it creates itself, so scenes need nothing set up.
    /// </summary>
    public class SceneTransition : MonoBehaviour
    {
        private const float FadeOutTime = 0.35f;
        private const float FadeInTime = 0.6f;

        /// <summary>A transition is running (fading out, loading or fading in).</summary>
        public static bool Busy { get; private set; }

        private static SceneTransition instance;
        private static AsyncOperation preload;
        private static string preloadScene;

        private CanvasGroup fader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Busy = false;
            instance = null;
            preload = null;
            preloadScene = null;
        }

        /// <summary>
        /// Starts loading <paramref name="scene"/> now but holds it back until <see cref="Go"/>. Only one scene can be
        /// held at a time (Unity queues every later load behind it), so a second preload is ignored.
        /// </summary>
        public static void Preload(string scene)
        {
            if (preload != null || !Application.CanStreamedLevelBeLoaded(scene)) return;
            preload = SceneManager.LoadSceneAsync(scene);
            if (preload == null) return;
            preload.allowSceneActivation = false;
            preloadScene = scene;
        }

        /// <summary>Fade out, switch to <paramref name="scene"/>, fade in. Ignored while a transition is running.</summary>
        public static void Go(string scene)
        {
            if (Busy) return;
            if (preload != null && preloadScene != scene)
            {
                // A held preload blocks every other load; the only sane way out is to finish it.
                Debug.LogWarning($"[SceneTransition] '{preloadScene}' is preloaded; going there instead of '{scene}'.");
                scene = preloadScene;
            }
            Get().StartCoroutine(instance.Run(scene));
        }

        private static SceneTransition Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("SceneTransition");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneTransition>();
            instance.Build();
            return instance;
        }

        private IEnumerator Run(string scene)
        {
            Busy = true;
            fader.blocksRaycasts = true;

            var music = BeatClock.Instance != null ? BeatClock.Instance.GetComponent<AudioSource>() : null;
            float musicStart = music != null ? music.volume : 0f;
            for (float t = 0f; t < FadeOutTime; t += Time.unscaledDeltaTime)
            {
                float k = t / FadeOutTime;
                fader.alpha = k;
                if (music != null) music.volume = musicStart * (1f - k);
                yield return null;
            }
            fader.alpha = 1f;
            if (music != null) music.volume = 0f;

            SongStarter.GestureAlreadyHappened = true; // the next scene's song starts straight away
            var op = preload ?? SceneManager.LoadSceneAsync(scene);
            preload = null;
            preloadScene = null;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            // Two frames so the new scene's Start()s have placed the camera before anything shows.
            yield return null;
            yield return null;

            for (float t = 0f; t < FadeInTime; t += Time.unscaledDeltaTime)
            {
                fader.alpha = 1f - t / FadeInTime;
                yield return null;
            }
            fader.alpha = 0f;
            fader.blocksRaycasts = false;
            Busy = false;
        }

        private void Build()
        {
            var canvasGo = new GameObject("FaderCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300; // over the title card, dialogue and HUD
            fader = canvasGo.GetComponent<CanvasGroup>();
            fader.alpha = 0f;
            fader.blocksRaycasts = false;
            fader.interactable = false;

            var black = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
            black.transform.SetParent(canvasGo.transform, false);
            black.color = Color.black;
            black.raycastTarget = true;
            var rt = black.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
