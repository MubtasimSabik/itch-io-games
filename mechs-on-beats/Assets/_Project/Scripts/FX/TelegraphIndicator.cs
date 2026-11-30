using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Warning chevron above an enemy during its wind-up. Pulses on the beat so the player can read when
    /// the strike lands; runs on unscaled time so it keeps pulsing through hit-stop.
    /// </summary>
    public class TelegraphIndicator : MonoBehaviour
    {
        [SerializeField] private Renderer icon;
        [SerializeField] private float baseScale = 0.6f;
        [SerializeField] private float pulse = 0.35f;

        private Vector3 baseLocalScale;

        private void Awake()
        {
            baseLocalScale = Vector3.one * baseScale;
            Hide();
        }

        public void Show() => icon.enabled = true;
        public void Hide() => icon.enabled = false;

        private void LateUpdate()
        {
            if (!icon.enabled) return;
            var clock = BeatClock.Instance;
            // Biggest right on the beat, shrinking through the bar: a visible metronome.
            float phase = clock != null && clock.IsPlaying ? clock.BeatPhase : Mathf.Repeat(Time.unscaledTime * 2f, 1f);
            icon.transform.localScale = baseLocalScale * (1f + pulse * (1f - phase));

            // Face the camera; the quad's visible side looks down -Z.
            var cam = Camera.main;
            if (cam != null) icon.transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
        }
    }
}
