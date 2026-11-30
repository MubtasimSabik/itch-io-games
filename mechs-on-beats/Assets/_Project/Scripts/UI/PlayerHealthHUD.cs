using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.UI
{
    /// <summary>Drives the player's segmented bar from the player's Health.</summary>
    public class PlayerHealthHUD : MonoBehaviour
    {
        [SerializeField] private SegmentedHealthBar bar;

        private Health health;

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerController>();
            health = player != null ? player.Health : null;
            if (health == null) return;
            health.Changed += OnChanged;
            bar.Segments = Mathf.Max(1, Mathf.RoundToInt(health.Max)); // one segment per hit point
            bar.SetNormalized(health.Normalized, instant: true);
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= OnChanged;
        }

        private void OnChanged(float current, float max) => bar.SetNormalized(max > 0f ? current / max : 0f);
    }
}
