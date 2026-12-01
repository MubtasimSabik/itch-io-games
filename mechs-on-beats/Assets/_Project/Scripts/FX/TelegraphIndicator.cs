using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// The icon over an enemy's head showing its state (developer design 2026-12-02): ! when it spots the player,
    /// an anger mark while fighting, a gear when low on health, ? when it loses the player. EnemyController picks
    /// the icon and tint (its HUD colour); this only displays it: texture + tint through a property block (one
    /// shared material), a gentle pulse on the beat, always facing the camera. Runs on unscaled time.
    /// </summary>
    public class TelegraphIndicator : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Renderer icon;
        [SerializeField] private float baseScale = 0.6f;
        [SerializeField] private float pulse = 0.15f;

        private Vector3 baseLocalScale;
        private MaterialPropertyBlock block;
        private Texture currentTexture;
        private Color currentColor;

        private void Awake()
        {
            baseLocalScale = Vector3.one * baseScale;
            block = new MaterialPropertyBlock();
            Hide();
        }

        /// <summary>Shows <paramref name="texture"/> tinted <paramref name="color"/>; null hides the icon.</summary>
        public void SetIcon(Texture texture, Color color)
        {
            if (texture == null)
            {
                Hide();
                return;
            }
            // Re-apply if anything else cleared the block (e.g. a flash on the whole character).
            if (texture != currentTexture || color != currentColor || !icon.HasPropertyBlock())
            {
                currentTexture = texture;
                currentColor = color;
                block.SetTexture(MainTexId, texture);
                block.SetColor(ColorId, color);
                icon.SetPropertyBlock(block);
            }
            if (!icon.enabled) icon.enabled = true;
        }

        public void Hide()
        {
            if (icon.enabled) icon.enabled = false;
        }

        private void LateUpdate()
        {
            if (!icon.enabled) return;
            var clock = BeatClock.Instance;
            float phase = clock != null && clock.IsPlaying ? clock.BeatPhase : Mathf.Repeat(Time.unscaledTime * 2f, 1f);
            icon.transform.localScale = baseLocalScale * (1f + pulse * (1f - phase));

            // Face the camera; the quad's visible side looks down -Z.
            var cam = Camera.main;
            if (cam != null) icon.transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
        }
    }
}
