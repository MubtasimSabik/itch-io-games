using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Top-centre beat bar: one cell per beat of the bar. The current beat's cell flashes on the beat and fades
    /// through it; the downbeat cell uses the accent colour. This is the player's only rhythm aid (no calibration),
    /// so it reads straight from BeatClock (audio time), not frame time.
    /// </summary>
    public class BeatIndicator : MonoBehaviour
    {
        [SerializeField] private Image[] cells;
        [SerializeField] private Color idleColor = new Color(0.16f, 0.14f, 0.32f, 0.9f);
        [SerializeField] private Color beatColor = new Color(0.54f, 0.36f, 1f);
        [SerializeField] private Color downbeatColor = new Color(1f, 0.17f, 0.84f);
        [Tooltip("Higher = the flash fades faster after the beat.")]
        [SerializeField] private float fadeSharpness = 2.5f;
        [Tooltip("Lit cell grows by this much on the beat.")]
        [SerializeField] private float pop = 0.25f;

        private void Update()
        {
            var clock = BeatClock.Instance;
            bool playing = clock != null && clock.IsPlaying && clock.CurrentBeat >= 0;
            int lit = playing ? clock.CurrentBeat % cells.Length : -1;
            // 1 on the beat, easing to 0 by the next one.
            float flash = playing ? Mathf.Pow(1f - clock.BeatPhase, fadeSharpness) : 0f;

            for (int i = 0; i < cells.Length; i++)
            {
                Color on = i == 0 ? downbeatColor : beatColor;
                float amount = i == lit ? flash : 0f;
                cells[i].color = Color.Lerp(idleColor, on, Mathf.Max(amount, i == lit ? 0.35f : 0f));
                cells[i].rectTransform.localScale = Vector3.one * (1f + pop * amount);
            }
        }
    }
}
