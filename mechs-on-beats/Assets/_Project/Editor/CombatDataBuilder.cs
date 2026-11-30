using NeonRhythmBrawl.Combat;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Creates the combat data assets with starting values. Existing assets are never overwritten,
    /// so values tuned in the Inspector survive a rebuild.
    /// </summary>
    public static class CombatDataBuilder
    {
        public const string FeelPath = "Assets/_Project/Data/FeelTuning.asset";
        public const string AttackFolder = "Assets/_Project/Data/Attacks";

        public static readonly string[] ComboPaths =
        {
            AttackFolder + "/Attack_1_Jab.asset",
            AttackFolder + "/Attack_2_Cross.asset",
            AttackFolder + "/Attack_3_Hook.asset",
        };

        [MenuItem("NRB/Build Combat Data")]
        public static void Build()
        {
            BuilderUtils.GetOrCreateAsset<FeelTuning>(FeelPath);
            BuilderUtils.EnsureFolder(AttackFolder);

            // Quick jab, heavier cross, launching hook finisher. Windows open right as the active frames end,
            // so a buffered press chains with no dead time.
            Seed(ComboPaths[0], a => a.EditorInit("Attack1", 5, 4, 12, 9,
                new Vector2(0.8f, 1.3f), new Vector2(1.2f, 0.9f), 10f, new Vector2(2.5f, 1.5f), 0.05f, 0.2f, 0.8f));
            Seed(ComboPaths[1], a => a.EditorInit("Attack2", 6, 4, 14, 10,
                new Vector2(0.9f, 1.3f), new Vector2(1.3f, 0.9f), 12f, new Vector2(3f, 1.5f), 0.07f, 0.25f, 1.0f));
            Seed(ComboPaths[2], a => a.EditorInit("Attack3", 8, 5, 22, -1,
                new Vector2(0.9f, 1.2f), new Vector2(1.5f, 1.2f), 20f, new Vector2(9f, 5f), 0.12f, 0.45f, 1.4f));

            AssetDatabase.SaveAssets();
            Debug.Log("[NRB] Combat data ready (existing assets untouched).");
        }

        public static AttackData[] LoadCombo()
        {
            var combo = new AttackData[ComboPaths.Length];
            for (int i = 0; i < ComboPaths.Length; i++) combo[i] = AssetDatabase.LoadAssetAtPath<AttackData>(ComboPaths[i]);
            return combo;
        }

        private static void Seed(string path, System.Action<AttackData> init)
        {
            if (AssetDatabase.LoadAssetAtPath<AttackData>(path) != null) return;
            var asset = ScriptableObject.CreateInstance<AttackData>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
        }
    }
}
