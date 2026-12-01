using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds the HUD's beat bar (track + travelling orb + target ring at the right end) and draws its sprites in
    /// code (white, tinted at runtime) into Art/UI/BeatBar/. "Swap Into HUD" replaces the old 4-cell
    /// BeatIndicator (or a previous BeatBar) inside the existing HUD prefab, leaving the rest of it untouched.
    /// </summary>
    public static class BeatBarBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/UI/BeatBar";
        private const string DiscPath = ArtFolder + "/beatbar_disc.png";
        private const string RingPath = ArtFolder + "/beatbar_ring.png";
        private const string GlowPath = ArtFolder + "/beatbar_glow.png";

        // Layout in HUD reference pixels (1920x1080).
        private const float TrackLength = 380f;
        private const float TrackHeight = 12f;
        private const float RingSize = 64f;
        private const float OrbSize = 26f;
        private const float Pad = 6f;

        [MenuItem("NRB/HUD/Swap In Beat Bar")]
        public static void SwapIntoHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HUDBuilder.PrefabPath);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    var child = root.transform.GetChild(i);
                    if (child.name == "BeatIndicator" || child.name == "BeatBar") Object.DestroyImmediate(child.gameObject);
                }
                Build(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, HUDBuilder.PrefabPath);
                Debug.Log("[NRB] Beat bar swapped into " + HUDBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static BeatBar Build(Transform parent)
        {
            var disc = GetSprite(DiscPath, DrawDisc);
            var ringSprite = GetSprite(RingPath, DrawRing);
            var glow = GetSprite(GlowPath, DrawGlow);

            float width = Pad + TrackLength + RingSize * 0.5f + Pad;
            var go = new GameObject("BeatBar", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, RingSize + Pad * 2f);
            rt.anchoredPosition = new Vector2(0f, -32f);

            float ringX = Pad + TrackLength;

            // Track: a dark rail with a thin warm line, running from the left end to the ring's centre.
            var track = Part("Track", rt, null, new Vector2(Pad + TrackLength * 0.5f, 0f), new Vector2(TrackLength, TrackHeight),
                BuilderUtils.Hex("#2A2140"));
            Part("Line", track, null, Vector2.zero, new Vector2(0f, 3f), new Color(1f, 0.45f, 0.2f, 0.6f), stretchX: true);

            // Ring glow, dark core and rim; the shockwave sits on top.
            var ringGlow = Part("RingGlow", rt, glow, new Vector2(ringX, 0f), Vector2.one * RingSize * 2.2f, Color.clear);
            var ring = Part("Ring", rt, ringSprite, new Vector2(ringX, 0f), Vector2.one * RingSize, Color.white);
            var core = Part("Core", ring, disc, Vector2.zero, Vector2.one * RingSize * 0.62f, BuilderUtils.Hex("#120E1C"));
            core.anchorMin = core.anchorMax = new Vector2(0.5f, 0.5f);
            core.anchoredPosition = Vector2.zero;

            var wave = Part("Shockwave", rt, ringSprite, new Vector2(ringX, 0f), Vector2.one * RingSize, Color.clear);

            // Orb last so it's drawn on top: you see it land in the ring's centre on the beat.
            var orb = Part("Orb", rt, disc, new Vector2(Pad, 0f), Vector2.one * OrbSize, Color.white);
            var orbGlow = Part("OrbGlow", orb, glow, Vector2.zero, Vector2.one * OrbSize * 2.4f, Color.clear);
            orbGlow.anchorMin = orbGlow.anchorMax = new Vector2(0.5f, 0.5f);
            orbGlow.anchoredPosition = Vector2.zero;

            var bar = go.AddComponent<BeatBar>();
            BuilderUtils.SetRef(bar, "track", track);
            BuilderUtils.SetRef(bar, "orb", orb);
            BuilderUtils.SetRef(bar, "orbImage", orb.GetComponent<Image>());
            BuilderUtils.SetRef(bar, "orbGlow", orbGlow.GetComponent<Image>());
            BuilderUtils.SetRef(bar, "ring", ring);
            BuilderUtils.SetRef(bar, "ringImage", ring.GetComponent<Image>());
            BuilderUtils.SetRef(bar, "ringGlow", ringGlow.GetComponent<Image>());
            BuilderUtils.SetRef(bar, "shockwave", wave);
            BuilderUtils.SetRef(bar, "shockwaveImage", wave.GetComponent<Image>());
            return bar;
        }

        /// <summary>A child image anchored to the parent's left-middle, centred on <paramref name="pos"/>.</summary>
        private static RectTransform Part(string name, RectTransform parent, Sprite sprite, Vector2 pos, Vector2 size,
            Color color, bool stretchX = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            if (stretchX)
            {
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
            }
            else rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        // ---------- Sprites (white, anti-aliased, drawn once) ----------

        private delegate float Shape(float r); // r = distance from centre, 0..1 at the texture's edge → alpha

        private static float DrawDisc(float r) => Mathf.Clamp01((0.94f - r) * 40f);

        private static float DrawRing(float r)
        {
            const float outer = 0.94f, inner = 0.70f;
            return Mathf.Clamp01((outer - r) * 40f) * Mathf.Clamp01((r - inner) * 40f);
        }

        private static float DrawGlow(float r)
        {
            float a = Mathf.Clamp01(1f - r);
            return a * a;
        }

        private static Sprite GetSprite(string path, Shape shape)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            BuilderUtils.EnsureFolder(ArtFolder);
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                float a = shape(Mathf.Sqrt(dx * dx + dy * dy));
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
