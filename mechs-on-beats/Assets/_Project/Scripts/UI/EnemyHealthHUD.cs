using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Right-side bar for the enemy you last hit: appears on a hit, follows that enemy's Health, and fades
    /// out after a few seconds without hits (or soon after the enemy dies).
    /// </summary>
    public class EnemyHealthHUD : MonoBehaviour
    {
        [SerializeField] private SegmentedHealthBar bar;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text nameLabel;
        [Tooltip("Hide this long after the last hit.")]
        [SerializeField] private float hideAfter = 3f;
        [Tooltip("Hide this long after the tracked enemy dies.")]
        [SerializeField] private float hideAfterDeath = 0.8f;
        [SerializeField] private float fadeSpeed = 4f;

        private Health tracked;
        private float hideAt;

        private void OnEnable() => GameEvents.OnHit += OnHit;

        private void OnDisable()
        {
            GameEvents.OnHit -= OnHit;
            Track(null);
        }

        private void Awake()
        {
            group.alpha = 0f;
        }

        private void OnHit(DamageInfo info)
        {
            var target = info.Target != null ? info.Target.Owner : null;
            if (target == null || !target.TryGetComponent(out EnemyController enemy)) return;
            if (!target.TryGetComponent(out Health health)) return;

            if (health != tracked)
            {
                Track(health);
                nameLabel.text = enemy.DisplayName;
                var color = enemy.HudColor;
                nameLabel.color = color;
                // Empty part of the bar: the same hue, very dark.
                bar.SetColors(color, new Color(color.r * 0.15f, color.g * 0.15f, color.b * 0.15f, 0.9f));
                bar.SetNormalized(health.Normalized, instant: true);
            }
            hideAt = Time.unscaledTime + (health.IsDead ? hideAfterDeath : hideAfter);
        }

        private void Track(Health health)
        {
            if (tracked != null)
            {
                tracked.Changed -= OnChanged;
                tracked.Died -= OnDied;
            }
            tracked = health;
            if (tracked != null)
            {
                tracked.Changed += OnChanged;
                tracked.Died += OnDied;
            }
        }

        private void OnChanged(float current, float max) => bar.SetNormalized(max > 0f ? current / max : 0f);

        private void OnDied() => hideAt = Mathf.Min(hideAt, Time.unscaledTime + hideAfterDeath);

        private void Update()
        {
            bool visible = tracked != null && Time.unscaledTime < hideAt;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (!visible && group.alpha <= 0f && tracked != null) Track(null);
        }
    }
}
