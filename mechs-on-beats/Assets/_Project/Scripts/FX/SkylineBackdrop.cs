using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// The neon city skyline (Art/Background/bg_skyline.png) as the farthest layer: a plain world-space quad far behind
    /// the level that you move and scale like any object (developer request 2026-12-02: it must be placeable by hand).
    /// Its depth gives the parallax for free (at ~100 m behind the street it drifts at about a sixth of the camera's
    /// speed). This component only keeps the picture's proportions: however wide you stretch the quad, the picture
    /// repeats (mirrored, so without seams) instead of stretching. <see cref="scrollOffset"/> slides which part shows.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SkylineBackdrop : MonoBehaviour
    {
        [Tooltip("Slides the picture sideways inside the quad, in picture widths.")]
        [SerializeField] private float scrollOffset = 0f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Vector3 appliedScale;
        private float appliedOffset = float.NaN;

        private void OnEnable()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            appliedOffset = float.NaN;
            Apply();
        }

        private void OnValidate() => appliedOffset = float.NaN;

        // Only does work when the quad's size or the offset changed (dragging it in the editor).
        private void Update()
        {
            if (transform.lossyScale != appliedScale || scrollOffset != appliedOffset) Apply();
        }

        private void Apply()
        {
            if (meshRenderer == null) return;
            Vector3 size = transform.lossyScale;
            var tex = meshRenderer.sharedMaterial != null ? meshRenderer.sharedMaterial.mainTexture : null;
            float aspect = tex != null ? (float)tex.width / tex.height : 2f;
            float tiles = Mathf.Abs(size.y) > 0.001f ? Mathf.Abs(size.x) / (Mathf.Abs(size.y) * aspect) : 1f;

            meshRenderer.GetPropertyBlock(block);
            block.SetVector(BaseMapSt, new Vector4(tiles, 1f, scrollOffset - tiles * 0.5f, 0f));
            meshRenderer.SetPropertyBlock(block);
            appliedScale = size;
            appliedOffset = scrollOffset;
        }
    }
}
