using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// The neon city skyline (Art/Background/bg_skyline.png) as the farthest layer. A quad kept a fixed
    /// <see cref="distance"/> in front of the camera and sized from the camera's frustum, so the city always fills the
    /// same part of the screen whatever the camera framing; the texture scrolls at <see cref="parallax"/> of the
    /// camera's movement, so it drifts slower than the street (depth) and repeats (mirrored) forever sideways.
    /// Placement is in screen fractions: the picture's ground line sits at <see cref="horizonScreenY"/> (hidden behind
    /// the street and walls), its tallest towers reach <see cref="towersScreenY"/>. Runs in edit mode so you can tune it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SkylineBackdrop : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("How far in front of the camera the picture hangs (keep it beyond all level geometry, inside the far clip).")]
        [SerializeField] private float distance = 120f;
        [Tooltip("0 = fixed to the screen, 1 = moves with the world. Low values read as far away.")]
        [SerializeField, Range(0f, 1f)] private float parallax = 0.12f;

        [Header("Screen placement (0 = bottom, 1 = top)")]
        [Tooltip("Where the picture's ground line (the buildings' feet) sits on screen.")]
        [SerializeField, Range(0f, 1f)] private float horizonScreenY = 0.38f;
        [Tooltip("Where the picture's tallest towers reach on screen.")]
        [SerializeField, Range(0f, 1.5f)] private float towersScreenY = 0.95f;
        [Tooltip("Horizontal nudge of the picture, in picture widths.")]
        [SerializeField] private float scrollOffset = 0f;

        [Header("The picture (fractions of its height, from the bottom)")]
        [SerializeField, Range(0f, 1f)] private float pictureGround = 0.13f;
        [SerializeField, Range(0f, 1f)] private float pictureTowers = 0.75f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || meshRenderer == null) return;

            Transform c = cam.transform;
            float frustumHeight = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float frustumWidth = frustumHeight * cam.aspect;

            float pictureSpan = Mathf.Max(0.01f, pictureTowers - pictureGround);
            float height = frustumHeight * (towersScreenY - horizonScreenY) / pictureSpan;
            // Screen fraction of the picture's centre: its ground line sits on the horizon.
            float centreScreenY = horizonScreenY + (0.5f - pictureGround) * height / frustumHeight;

            float width = frustumWidth * 1.1f; // a margin so the edges never show
            transform.SetPositionAndRotation(
                c.position + c.forward * distance + c.up * ((centreScreenY - 0.5f) * frustumHeight),
                c.rotation);
            transform.localScale = new Vector3(width, height, 1f);

            var tex = meshRenderer.sharedMaterial != null ? meshRenderer.sharedMaterial.mainTexture : null;
            float aspect = tex != null ? (float)tex.width / tex.height : 2f;
            float tileWidth = height * aspect;
            float tiles = width / tileWidth;
            float offset = scrollOffset + c.position.x * parallax / tileWidth - tiles * 0.5f;

            meshRenderer.GetPropertyBlock(block);
            block.SetVector(BaseMapSt, new Vector4(tiles, 1f, offset, 0f));
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
