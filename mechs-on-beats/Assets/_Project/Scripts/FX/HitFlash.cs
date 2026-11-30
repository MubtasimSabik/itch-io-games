using NeonRhythmBrawl.Combat;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Flashes the character's renderers on hit via a MaterialPropertyBlock (no material instances).
    /// On-beat hits flash white, others flash the character's own colour. Runs on unscaled time so the
    /// flash stays visible through hit-stop.
    /// </summary>
    [RequireComponent(typeof(Hurtbox))]
    public class HitFlash : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private FeelTuning feel;
        [SerializeField] private Color flashColor = new Color(1f, 0.17f, 0.84f);
        [SerializeField] private Color onBeatColor = Color.white;
        [SerializeField] private float intensity = 4f;

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Hurtbox hurtbox;
        private float flashUntil;
        private bool flashing;

        private void Awake()
        {
            hurtbox = GetComponent<Hurtbox>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        private void OnEnable() => hurtbox.Hurt += OnHurt;
        private void OnDisable() => hurtbox.Hurt -= OnHurt;

        private void OnHurt(DamageInfo info)
        {
            var color = (info.OnBeat ? onBeatColor : flashColor) * intensity;
            block.SetColor(EmissionColorId, color);
            block.SetColor(BaseColorId, Color.white);
            foreach (var r in renderers) r.SetPropertyBlock(block);
            flashUntil = Time.unscaledTime + (feel != null ? feel.HitFlashDuration : 0.08f);
            flashing = true;
        }

        private void Update()
        {
            if (!flashing || Time.unscaledTime < flashUntil) return;
            flashing = false;
            foreach (var r in renderers) r.SetPropertyBlock(null);
        }
    }
}
