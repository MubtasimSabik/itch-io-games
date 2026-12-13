using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// The icon over an enemy's head showing its state (developer design 2026-12-02): ! when it spots the player,
    /// an anger mark while fighting, a gear when low on health, ? when it loses the player. EnemyController picks
    /// the icon and tint (its HUD colour); this only displays it: texture + tint through a property block (one
    /// shared material), a gentle pulse on the beat, always facing the camera. Runs on unscaled time.
    /// Drawn with the OverlayIcon shader (Resources/Shaders), on top of everything, so platforms never cover it
    /// (developer 2026-12-13).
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
        private bool spinning;
        private float spinAngle;

        private static Material overlayMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => overlayMaterial = null;

        private void Awake()
        {
            if (overlayMaterial == null)
            {
                var shader = Resources.Load<Shader>("Shaders/OverlayIcon");
                if (shader != null) overlayMaterial = new Material(shader) { name = "StatusIcon (Overlay)" };
            }
            if (overlayMaterial != null && icon != null)
            {
                icon.sharedMaterial = overlayMaterial;
                icon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            baseLocalScale = Vector3.one * baseScale;
            block = new MaterialPropertyBlock();
            Hide();
        }

        /// <summary>Shows <paramref name="texture"/> tinted <paramref name="color"/>; null hides the icon.
        /// <paramref name="spin"/> turns it round and round (the stunned star).</summary>
        public void SetIcon(Texture texture, Color color, bool spin = false)
        {
            spinning = spin;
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
            if (spinning) spinAngle = Mathf.Repeat(spinAngle - 300f * Time.unscaledDeltaTime, 360f);
            else spinAngle = 0f;
            if (cam != null) icon.transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, spinAngle);
        }
    }
}
