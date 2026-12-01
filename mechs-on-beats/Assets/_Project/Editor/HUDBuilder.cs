using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Prefabs/HUD.prefab: an overlay canvas with the player's health bar (top-left, steel frame +
    /// solid neon green fill) and the enemy bar (top-right, magenta, shown on hit). Rebuild after layout changes.
    /// The bars use SegmentedHealthBar with 1 segment (a solid bar); raise the count to split them again.
    /// </summary>
    public static class HUDBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/HUD.prefab";

        // Steel frame colours and segment colours.
        private static readonly Color SteelOuter = BuilderUtils.Hex("#8C96A3");
        private static readonly Color SteelInner = BuilderUtils.Hex("#262B33");
        private static readonly Color NeonGreen = BuilderUtils.Hex("#39FF6A");
        private static readonly Color GreenEmpty = BuilderUtils.Hex("#0E1F14");
        private static readonly Color NeonMagenta = BuilderUtils.Hex("#FF2BD6");
        private static readonly Color MagentaEmpty = BuilderUtils.Hex("#260A22");

        [MenuItem("NRB/Build HUD")]
        public static GameObject Build()
        {
            var root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Player: top-left.
            var playerBar = BuildBar(root.transform, "PlayerHealth", new Vector2(0f, 1f), new Vector2(40f, -40f),
                new Vector2(560f, 44f), NeonGreen, GreenEmpty, segments: 1);
            var playerHud = root.AddComponent<PlayerHealthHUD>();
            BuilderUtils.SetRef(playerHud, "bar", playerBar);

            // Enemy: top-right, name above the bar, hidden until something is hit.
            var panel = new GameObject("EnemyHealth", typeof(RectTransform), typeof(CanvasGroup));
            var prt = (RectTransform)panel.transform;
            prt.SetParent(root.transform, false);
            Anchor(prt, new Vector2(1f, 1f), new Vector2(-40f, -32f), new Vector2(460f, 82f));
            var group = panel.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var label = new GameObject("Name", typeof(RectTransform), typeof(Text));
            var lrt = (RectTransform)label.transform;
            lrt.SetParent(prt, false);
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(1f, 1f);
            lrt.sizeDelta = new Vector2(0f, 30f);
            lrt.anchoredPosition = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 24;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleRight;
            text.color = NeonMagenta;
            text.text = "GRUNT";

            var enemyBar = BuildBar(prt, "Bar", new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(460f, 40f), NeonMagenta, MagentaEmpty, segments: 1);

            var enemyHud = panel.AddComponent<EnemyHealthHUD>();
            BuilderUtils.SetRef(enemyHud, "bar", enemyBar);
            BuilderUtils.SetRef(enemyHud, "group", group);
            BuilderUtils.SetRef(enemyHud, "nameLabel", text);

            BuildBeatIndicator(root.transform);

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[NRB] Built " + PrefabPath);
            return prefab;
        }

        /// <summary>Steel frame (light rim around a dark inset) with a segment strip inside.</summary>
        private static SegmentedHealthBar BuildBar(Transform parent, string name, Vector2 corner, Vector2 position,
            Vector2 size, Color fill, Color empty, int segments)
        {
            var frame = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)frame.transform;
            rt.SetParent(parent, false);
            Anchor(rt, corner, position, size);
            frame.GetComponent<Image>().color = SteelOuter;

            var inset = new GameObject("Inset", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)inset.transform;
            irt.SetParent(rt, false);
            Stretch(irt, 3f);
            inset.GetComponent<Image>().color = SteelInner;

            var strip = new GameObject("Segments", typeof(RectTransform));
            var srt = (RectTransform)strip.transform;
            srt.SetParent(irt, false);
            Stretch(srt, 4f);

            var bar = frame.AddComponent<SegmentedHealthBar>();
            BuilderUtils.SetRef(bar, "segmentRoot", srt);
            var so = new SerializedObject(bar);
            so.FindProperty("segments").intValue = segments;
            so.FindProperty("fillColor").colorValue = fill;
            so.FindProperty("emptyColor").colorValue = empty;
            so.ApplyModifiedPropertiesWithoutUndo();
            return bar;
        }

        /// <summary>Top-centre row of 4 cells, one per beat of the bar, inside a thin steel frame.</summary>
        private static void BuildBeatIndicator(Transform parent)
        {
            const int beats = 4;
            const float cellW = 46f, cellH = 14f, gap = 8f, pad = 6f;
            var frame = new GameObject("BeatIndicator", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)frame.transform;
            rt.SetParent(parent, false);
            Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                new Vector2(beats * cellW + (beats - 1) * gap + pad * 2f, cellH + pad * 2f));
            frame.GetComponent<Image>().color = SteelInner;

            var cells = new Image[beats];
            for (int i = 0; i < beats; i++)
            {
                var cell = new GameObject("Beat" + (i + 1), typeof(RectTransform), typeof(Image));
                var crt = (RectTransform)cell.transform;
                crt.SetParent(rt, false);
                crt.anchorMin = crt.anchorMax = new Vector2(0f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(cellW, cellH);
                crt.anchoredPosition = new Vector2(pad + cellW * 0.5f + i * (cellW + gap), 0f);
                cells[i] = cell.GetComponent<Image>();
            }

            var indicator = frame.AddComponent<BeatIndicator>();
            var so = new SerializedObject(indicator);
            var arr = so.FindProperty("cells");
            arr.arraySize = beats;
            for (int i = 0; i < beats; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = cells[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Anchor(RectTransform rt, Vector2 corner, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = corner;
            rt.pivot = corner;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
