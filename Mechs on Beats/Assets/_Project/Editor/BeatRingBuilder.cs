using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds the HUD's beat ring (one small soft-blue circle) and draws its sprites in code (white, tinted at
    /// runtime) into Art/UI/BeatBar/. "Swap In Beat Ring" replaces any older beat display (BeatIndicator, BeatBar,
    /// BeatRing) inside the existing HUD prefab, leaving the rest of it untouched; values tuned on an existing
    /// BeatRing component (colours, timings) are carried over to the new one.
    /// </summary>
    public static class BeatRingBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/UI/BeatBar";
        private const string DiscPath = ArtFolder + "/beatbar_disc.png";
        private const string RingPath = ArtFolder + "/beatbar_ring.png";
        private const string GlowPath = ArtFolder + "/beatbar_glow.png";
        private const string ThinRingPath = ArtFolder + "/beatbar_ring_thin.png";

        private const float RingSize = 44f; // HUD reference pixels (1920x1080)

        private static readonly string[] OldNames = { "BeatIndicator", "BeatBar", "BeatRing" };

        [MenuItem("NRB/HUD/Swap In Beat Ring")]
        public static void SwapIntoHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HUDBuilder.PrefabPath);
            try
            {
                var old = root.GetComponentInChildren<BeatRing>(true);
                string tuned = old != null ? EditorJsonUtility.ToJson(old) : null;
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    var child = root.transform.GetChild(i);
                    if (System.Array.IndexOf(OldNames, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
                }
                var ring = Build(root.transform);
                if (tuned != null)
                {
                    EditorJsonUtility.FromJsonOverwrite(tuned, ring);
                    Wire(ring); // the copied references point at the deleted objects
                }
                PrefabUtility.SaveAsPrefabAsset(root, HUDBuilder.PrefabPath);
                Debug.Log("[NRB] Beat ring swapped into " + HUDBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static BeatRing Build(Transform parent)
        {
            var disc = GetSprite(DiscPath, DrawDisc);
            var ringSprite = GetSprite(RingPath, DrawRing);
            var glow = GetSprite(GlowPath, DrawGlow);
            var thinRing = GetSprite(ThinRingPath, DrawThinRing);

            var go = new GameObject("BeatRing", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = Vector2.one * RingSize;
            rt.anchoredPosition = new Vector2(0f, -36f);

            var ringGlow = Part("Glow", rt, glow, Vector2.one * RingSize * 2.2f, Color.clear);
            var ring = Part("Ring", rt, ringSprite, Vector2.one * RingSize, Color.white);
            Part("Core", ring, disc, Vector2.one * RingSize * 0.62f, new Color(0.05f, 0.07f, 0.14f, 0.6f));
            var wave = Part("Shockwave", rt, ringSprite, Vector2.one * RingSize, Color.clear);
            var approach = Part("Approach", rt, thinRing, Vector2.one * RingSize, Color.clear);

            var beatRing = go.AddComponent<BeatRing>();
            Wire(beatRing);
            return beatRing;
        }

        private static void Wire(BeatRing beatRing)
        {
            var t = beatRing.transform;
            var ring = (RectTransform)t.Find("Ring");
            var wave = (RectTransform)t.Find("Shockwave");
            var approach = (RectTransform)t.Find("Approach");
            BuilderUtils.SetRef(beatRing, "ring", ring);
            BuilderUtils.SetRef(beatRing, "ringImage", ring.GetComponent<Image>());
            BuilderUtils.SetRef(beatRing, "ringGlow", t.Find("Glow").GetComponent<Image>());
            BuilderUtils.SetRef(beatRing, "shockwave", wave);
            BuilderUtils.SetRef(beatRing, "shockwaveImage", wave.GetComponent<Image>());
            BuilderUtils.SetRef(beatRing, "approach", approach);
            BuilderUtils.SetRef(beatRing, "approachImage", approach.GetComponent<Image>());
        }

        /// <summary>A centred child image.</summary>
        private static RectTransform Part(string name, RectTransform parent, Sprite sprite, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        // ---------- Sprites (white, anti-aliased, drawn once) ----------

        private delegate float Shape(float r); // r = distance from centre, 1 at the texture's edge → alpha

        private static float DrawDisc(float r) => Mathf.Clamp01((0.94f - r) * 40f);

        private static float DrawRing(float r)
        {
            const float outer = 0.94f, inner = 0.70f;
            return Mathf.Clamp01((outer - r) * 40f) * Mathf.Clamp01((r - inner) * 40f);
        }

        // Drawn at ring size; it scales up to 2-3x, so a thin line here stays a fine line on screen.
        private static float DrawThinRing(float r)
        {
            const float outer = 0.95f, inner = 0.86f;
            return Mathf.Clamp01((outer - r) * 60f) * Mathf.Clamp01((r - inner) * 60f);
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
