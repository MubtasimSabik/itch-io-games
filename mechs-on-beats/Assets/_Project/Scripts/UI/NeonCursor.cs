using UnityEngine;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// The game's mouse cursor (developer 2026-12-13): a neon triangle pointing up-left (cyan glowing edge, dark navy
    /// fill, magenta inner rim), drawn in code at startup and set as the hardware cursor, so no scene or asset wiring.
    /// 32 px: browsers ignore larger CSS cursors, and the web build is the one that ships.
    /// </summary>
    public static class NeonCursor
    {
        private const int Size = 32;
        // Triangle corners in pixels, y down from the top-left; the first is the tip (the click point).
        private static readonly Vector2 Tip = new Vector2(2f, 2f);
        private static readonly Vector2 Right = new Vector2(25f, 11f);
        private static readonly Vector2 Bottom = new Vector2(11f, 25f);

        private static readonly Color Edge = new Color(0.75f, 1f, 1f);         // the bright core line
        private static readonly Color Glow = new Color(0f, 0.94f, 1f);          // #00F0FF
        private static readonly Color Rim = new Color(1f, 0.17f, 0.84f);        // #FF2BD6
        private static readonly Color Fill = new Color(0.043f, 0.039f, 0.12f);  // #0B0A1F

        private static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            if (texture == null) texture = Draw();
            Cursor.SetCursor(texture, Tip, CursorMode.Auto);
        }

        private static Texture2D Draw()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "NeonCursor", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = SignedDistance(new Vector2(x + 0.5f, y + 0.5f)); // < 0 inside
                Color c = Color.clear;

                // Outer glow, fading over 3 px.
                if (d > 0f) c = WithAlpha(Glow, Mathf.Clamp01(1f - d / 3f) * 0.55f);
                // Fill, with a thin magenta rim just inside the edge.
                if (d < 0f) c = Color.Lerp(Rim, Fill, Mathf.Clamp01((-d - 1.6f) / 1.2f)) * new Color(1f, 1f, 1f, 0.92f);
                // The bright neon line on the edge, anti-aliased.
                float line = Mathf.Clamp01(1.4f - Mathf.Abs(d));
                c = Over(WithAlpha(Edge, line), c);

                pixels[(Size - 1 - y) * Size + x] = c; // texture rows run bottom-up
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static float SignedDistance(Vector2 p)
        {
            float d = Mathf.Min(Segment(p, Tip, Right), Mathf.Min(Segment(p, Right, Bottom), Segment(p, Bottom, Tip)));
            return Inside(p) ? -d : d;
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        private static bool Inside(Vector2 p)
        {
            float c1 = Cross(Right - Tip, p - Tip), c2 = Cross(Bottom - Right, p - Right), c3 = Cross(Tip - Bottom, p - Bottom);
            return (c1 >= 0f && c2 >= 0f && c3 >= 0f) || (c1 <= 0f && c2 <= 0f && c3 <= 0f);
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private static Color Over(Color top, Color bottom)
        {
            float a = top.a + bottom.a * (1f - top.a);
            if (a <= 0f) return Color.clear;
            Color rgb = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
            return new Color(rgb.r, rgb.g, rgb.b, a);
        }
    }
}
