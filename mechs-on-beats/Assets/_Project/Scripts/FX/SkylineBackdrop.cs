using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// A background picture (the neon skyline, the factory and foundry halls) on a plain world-space quad far behind
    /// the level that you move and scale like any object (developer request 2026-12-02: placeable by hand). Its depth
    /// gives the parallax. Two ways to fill the quad:
    /// <see cref="repeat"/> on: the picture keeps its proportions and repeats (mirrored, so without seams) however
    /// wide the quad is stretched (the skyline). Off: the picture is shown exactly once across the whole quad, never
    /// repeated (the indoor halls, developer 2026-12-02); size the quad to the picture's proportions.
    /// <see cref="beatPulse"/> brightens it on every beat (the global _NeonBeatPulse set by FX/BeatPulse), so the
    /// whole room breathes with the music; 0 = still.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SkylineBackdrop : MonoBehaviour
    {
        [Tooltip("On: repeat the picture (mirrored) along the quad's width. Off: show it once, stretched to the quad.")]
        [SerializeField] private bool repeat = true;
        [Tooltip("Slides the picture sideways inside the quad, in picture widths (repeat only).")]
        [SerializeField] private float scrollOffset = 0f;

        [Header("Look")]
        [Tooltip("Colour multiplier (above 1 brightens the lines and lights into the bloom).")]
        [SerializeField, ColorUsage(false, true)] private Color tint = Color.white;
        [Tooltip("Extra brightness on each beat (0.2 = 20% brighter on the beat, easing off through it).")]
        [SerializeField, Range(0f, 1f)] private float beatPulse = 0f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PulseId = Shader.PropertyToID("_NeonBeatPulse");
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Vector3 appliedScale;
        private bool dirty = true;
        private float appliedPulse = -1f;

        private void OnEnable()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            dirty = true;
            Apply(0f);
        }

        private void OnValidate() => dirty = true;

        /// <summary>Re-applies the layout now (builders call it after changing the settings from code).</summary>
        public void Refresh()
        {
            if (meshRenderer == null) OnEnable();
            Apply(0f);
        }

        // Only does work when something changed: the quad's size (dragging it), a setting, or the beat.
        private void Update()
        {
            float pulse = Application.isPlaying && beatPulse > 0f ? Shader.GetGlobalFloat(PulseId) : 0f;
            if (dirty || transform.lossyScale != appliedScale || !Mathf.Approximately(pulse, appliedPulse)) Apply(pulse);
        }

        private void Apply(float pulse)
        {
            if (meshRenderer == null) return;
            Vector4 st = new Vector4(1f, 1f, 0f, 0f);
            if (repeat)
            {
                Vector3 size = transform.lossyScale;
                var tex = meshRenderer.sharedMaterial != null ? meshRenderer.sharedMaterial.mainTexture : null;
                float aspect = tex != null ? (float)tex.width / tex.height : 2f;
                float tiles = Mathf.Abs(size.y) > 0.001f ? Mathf.Abs(size.x) / (Mathf.Abs(size.y) * aspect) : 1f;
                st = new Vector4(tiles, 1f, scrollOffset - tiles * 0.5f, 0f);
            }

            meshRenderer.GetPropertyBlock(block);
            block.SetVector(BaseMapSt, st);
            block.SetColor(BaseColor, tint * (1f + beatPulse * pulse));
            meshRenderer.SetPropertyBlock(block);
            appliedScale = transform.lossyScale;
            appliedPulse = pulse;
            dirty = false;
        }
    }
}
