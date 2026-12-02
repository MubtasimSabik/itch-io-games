using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Cartoon "seeing stars" over a staggered or stunned character (developer 2026-12-02: no stagger indicator):
    /// three yellow stars circling above the head, plus a small recoil tilt of the model so the flinch reads. The owner
    /// sets <see cref="Shown"/> each frame (enemies while staggered, the player while in hitstun). Created at runtime
    /// by <see cref="Create"/>, no prefab or art needed: the star sprite is drawn in code once. No allocations per frame.
    /// </summary>
    public class StunStars : MonoBehaviour
    {
        private const int StarCount = 3;
        private static Sprite starSprite;

        [SerializeField] private float radius = 0.45f;
        [Tooltip("Turns per second.")]
        [SerializeField] private float spin = 1.1f;
        [SerializeField] private float starSize = 0.32f;
        [SerializeField] private Color colour = new Color(1f, 0.9f, 0.25f, 1f);
        [Tooltip("How far the model leans back while staggered (degrees).")]
        [SerializeField] private float recoilTilt = 12f;

        private readonly Transform[] stars = new Transform[StarCount];
        private SpriteRenderer[] renderers;
        private Transform model;
        private float show;      // 0..1 fade
        private float angle;
        private float recoil;    // 0..1, eases in/out with Shown
        private bool starsVisible = true;

        /// <summary>Whether the stars should be on (set every frame by the owner).</summary>
        public bool Shown { get; set; }

        /// <summary>
        /// Adds stars to <paramref name="owner"/> at <paramref name="height"/> above its root; <paramref name="tiltTarget"/>
        /// (the model, optional) gets the recoil lean on top of whatever rotation its owner gives it each frame.
        /// </summary>
        public static StunStars Create(Transform owner, float height, Transform tiltTarget, bool showStars = true)
        {
            var go = new GameObject("StunStars");
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            var stars = go.AddComponent<StunStars>();
            stars.model = tiltTarget;
            stars.starsVisible = showStars;
            return stars;
        }

        private void Awake()
        {
            if (starSprite == null) starSprite = MakeStarSprite();
            renderers = new SpriteRenderer[StarCount];
            for (int i = 0; i < StarCount; i++)
            {
                var go = new GameObject("Star" + i);
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * starSize;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = starSprite;
                sr.color = new Color(colour.r, colour.g, colour.b, 0f);
                sr.sortingOrder = 50;
                stars[i] = go.transform;
                renderers[i] = sr;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            show = Mathf.MoveTowards(show, Shown && starsVisible ? 1f : 0f, dt * 6f);
            recoil = Mathf.MoveTowards(recoil, Shown ? 1f : 0f, dt * (Shown ? 10f : 4f));
            if (show <= 0f && recoil <= 0f) return;

            angle += spin * 360f * dt;
            for (int i = 0; i < StarCount; i++)
            {
                // A flat circle around the head (x across, z into the screen) so it reads as orbiting in 2.5D.
                float a = (angle + i * 360f / StarCount) * Mathf.Deg2Rad;
                stars[i].localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a * 2f) * 0.05f, Mathf.Sin(a) * radius * 0.6f);
                stars[i].localRotation = Quaternion.Euler(0f, 0f, angle * 1.5f);
                var c = colour;
                // Stars behind the head fade a little: depth cue.
                c.a = show * (0.65f + 0.35f * (1f - (Mathf.Sin(a) * 0.5f + 0.5f)));
                renderers[i].color = c;
            }

            // The owner sets the model's facing rotation in Update; lean it back on top, away from its facing.
            if (model != null && recoil > 0f)
                model.rotation = Quaternion.AngleAxis(recoilTilt * recoil * Mathf.Sign(model.forward.x), Vector3.forward) * model.rotation;
        }

        /// <summary>A soft-edged white five-pointed star, made once.</summary>
        private static Sprite MakeStarSprite()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var outer = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 0.48f : 0.2f;
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                outer[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // 4x supersampling for a smooth edge.
                    int inside = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            if (InPolygon(new Vector2((x + 0.25f + sx * 0.5f) / size, (y + 0.25f + sy * 0.5f) / size), outer)) inside++;
                    byte alpha = (byte)(inside * 255 / 4);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}
