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
            AttackFolder + "/Attack_2_Backhand.asset",
            AttackFolder + "/Attack_3_Uppercut.asset",
        };

        public const string KickPath = AttackFolder + "/Attack_Kick.asset";
        public const string AirPunchPath = AttackFolder + "/Air_Punch.asset";
        public const string AirUppercutPath = AttackFolder + "/Air_Uppercut.asset";
        public const string AirKickPath = AttackFolder + "/Air_Kick.asset";
        public const string DiveStompPath = AttackFolder + "/Air_DiveStomp.asset";

        [MenuItem("NRB/Build Combat Data")]
        public static void Build()
        {
            BuilderUtils.GetOrCreateAsset<FeelTuning>(FeelPath);
            BuilderUtils.EnsureFolder(AttackFolder);

            // Quick jab, wide backhand, launching uppercut finisher. Windows open right as the active frames end,
            // so a buffered press chains with no dead time.
            Seed(ComboPaths[0], a => a.EditorInit("Attack1", 5, 4, 12, 9,
                new Vector2(0.8f, 1.3f), new Vector2(1.2f, 0.9f), 10f, new Vector2(1.0f, 0.8f), 0.05f, 0.2f, 0f));
            // Backhand (Sword_Regular_B): squeezed from 0.53 s to 0.4 s; the sweep passes through ~half way.
            Seed(ComboPaths[1], a => a.EditorInit("Attack2", 11, 4, 9, 15,
                new Vector2(0.9f, 1.3f), new Vector2(1.6f, 1.0f), 12f, new Vector2(1.2f, 0.8f), 0.07f, 0.25f, 0f));
            // Uppercut (Sword_Regular_A): the arm connects ~57% through the clip, so startup is long and the
            // knockback is mostly upward, a launcher. Hitbox matches Attack2's (the tall box felt off).
            Seed(ComboPaths[2], a => a.EditorInit("Attack3", 17, 4, 9, -1,
                new Vector2(0.9f, 1.3f), new Vector2(1.6f, 1.0f), 20f, new Vector2(2.5f, 9f), 0.12f, 0.45f, 0f));
            // Kick (cyber Kick_Right): peaks mid-clip. Heavier than a punch; will cost more stamina later.
            // Window at 20 (end of active): it can be combo step 2 (Attack1 → Kick → Attack3).
            Seed(KickPath, a => a.EditorInit("Kick", 15, 5, 16, 20,
                new Vector2(1.0f, 1.1f), new Vector2(1.5f, 0.9f), 18f, new Vector2(6f, 2.5f), 0.10f, 0.35f, 0f));

            // Air: punch (Punch_Cross arms), uppercut (alias of the ground uppercut), flying kick (alias).
            Seed(AirPunchPath, a => a.EditorInit("AirPunch", 6, 4, 10, -1,
                new Vector2(0.9f, 1.2f), new Vector2(1.3f, 1.0f), 9f, new Vector2(3f, 2f), 0.05f, 0.2f, 0f));
            Seed(AirUppercutPath, a => a.EditorInit("AirUppercut", 12, 4, 10, -1,
                new Vector2(0.7f, 1.7f), new Vector2(1.3f, 1.8f), 12f, new Vector2(1.5f, 10f), 0.08f, 0.3f, 0f));
            Seed(AirKickPath, a => a.EditorInit("AirKick", 12, 6, 12, -1,
                new Vector2(1.0f, 1.0f), new Vector2(1.5f, 1.0f), 14f, new Vector2(6f, 3f), 0.08f, 0.3f, 0f));
            // EXPERIMENTAL dive stomp: startup = hover frames, recovery = landing lag on a miss.
            Seed(DiveStompPath, a =>
            {
                a.EditorInit("DiveStomp", 6, 1, 12, -1,
                    new Vector2(0f, 0.3f), new Vector2(1.2f, 0.9f), 14f, new Vector2(3f, 4f), 0.08f, 0.35f, 0f);
                a.EditorSetUseAnimationEvents(false);
            });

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
