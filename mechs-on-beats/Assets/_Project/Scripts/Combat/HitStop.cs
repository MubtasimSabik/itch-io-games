using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// The only thing allowed to touch Time.timeScale. Hit-stop freezes gameplay briefly on impact; the
    /// beat clock runs on audio time so the music never stutters. F3 toggles slow-mo for checking hit feel.
    /// Overlapping requests extend to the longest, they don't stack.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class HitStop : MonoBehaviour
    {
        public static HitStop Instance { get; private set; }

        [SerializeField] private FeelTuning feel;
        [Tooltip("Time scale during a hit-stop. Tiny but non-zero keeps animators from snapping when it resumes.")]
        [SerializeField] private float stopScale = 0.02f;

        private float stopUntilUnscaled;
        private bool slowMo;

        public bool IsStopped => Time.unscaledTime < stopUntilUnscaled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
        }

        public void Request(float seconds)
        {
            if (!(seconds > 0f)) return; // also rejects NaN, which would wedge the stop timer
            stopUntilUnscaled = Mathf.Max(stopUntilUnscaled, Time.unscaledTime + seconds);
            Time.timeScale = stopScale;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && Debug.isDebugBuild && kb.f3Key.wasPressedThisFrame) slowMo = !slowMo;

            float baseScale = slowMo && feel != null ? feel.SlowMoScale : 1f;
            Time.timeScale = GamePause.IsPaused ? 0f : IsStopped ? stopScale : baseScale;
        }
    }
}
