using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.Story;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage1.unity, "The Streets" (title card; design name "The Neon Mile"). The design (intent,
    /// encounters, pacing, readability) lives in docs/levels/stage1.md; this is its blockout. Street → climb → Roof A →
    /// running-jump gap → split-level Roof B → climb → Roof C (Boss George, with his intro talk) → exit door, rising
    /// from 0 to 10 m. Every step up ≤ 2.2 m (jump 3.2 m; across ~3 m walking, ~5.9 m running), no death pits.
    /// Shared pieces come from <see cref="StageBuildKit"/>.
    /// Created ONCE: "NRB/Build Stage 1 Scene" refuses to overwrite it; the "(overwrite)" item does. The "NRB/Stage 1/…"
    /// items add single features to the open scene without rebuilding it.
    /// </summary>
    public static class Stage1SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage1.unity";
        public const string Title = "THE STREETS";
        private const string MusicPath = "Assets/_Project/Audio/Music/section3.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/section3_BeatMap.asset";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string BossGeorge = "Assets/_Project/Prefabs/Boss_George.prefab";
        private const string GeorgeIntroPath = "Assets/_Project/Data/Story/Dialogue/Stage1_George_Intro.asset";

        private const float MinX = -4f;
        private const float MaxX = 154f;

        // Roof heights (gameplay-critical: see docs/levels/stage1.md before changing).
        private const float RoofA = 6f, RoofB = 6f, BlockB = 8.2f, RoofC = 10f;

        [MenuItem("NRB/Build Stage 1 Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Stage 1 scene already exists; not overwriting your layout. Use 'Build Stage 1 Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Stage 1 Scene (overwrite)")]
        public static void Build()
        {
            var scene = Begin();
            var level = new GameObject("Level").transform;

            // ---- Solid structure (Ground layer, tiled metal) ----
            var structure = Group("Structure", level);
            float midX = (MinX + MaxX) / 2f, length = MaxX - MinX;
            // 4 m deep so its front face fills the bottom of the screen.
            Solid("Street", structure, MinX, MaxX, -4f, 0f);
            SandboxSceneBuilder.Decor("Strip_Curb", structure, new Vector3(midX, 0.02f, -FloorDepth / 2f - 0.01f), new Vector3(length, 0.05f, 0.05f), CyanStrip);
            Solid("Wall_Left", structure, MinX - 1f, MinX, 0f, 18f);
            Solid("Wall_Right", structure, MaxX, MaxX + 1f, 0f, 18f);
            Building("Building_A", structure, 56f, 80f, RoofA);
            Building("Building_B", structure, 84.5f, 118f, RoofB);
            Building("Block_B", structure, 96f, 101f, BlockB, RoofB);
            Building("Building_C", structure, 118f, MaxX, RoofC);

            // ---- One-way platforms (kit slabs over exact colliders) ----
            var platforms = Group("Platforms", structure);
            Platform("E1_FireEscape", platforms, 22f, 26f, 2.6f);
            Platform("Climb1_Step1", platforms, 44f, 49.5f, 2.2f);
            Platform("Climb1_Step2", platforms, 50f, 55.5f, 4.2f);
            Platform("Optional_HealthLedge", platforms, 50f, 53.5f, 8f);
            Platform("E2_RoofPerch", platforms, 66f, 70f, 8.4f);
            Platform("Gap_Ledge_1", platforms, 80.3f, 82f, 2.2f);
            Platform("Gap_Ledge_2", platforms, 82.6f, 84.3f, 4.2f);
            Platform("Climb2_Step", platforms, 112f, 116f, 8f);
            Platform("Boss_Perch_L", platforms, 126f, 130f, 12.4f);
            Platform("Boss_Perch_R", platforms, 140f, 144f, 12.4f);

            // ---- Backdrop: low back wall along the street, rails along the roofs, the skyline far behind ----
            var backdrop = Group("Backdrop", level);
            Material[] strips = { CyanStrip, MagentaStrip, VioletStrip };
            float[] wallHeights = { 2.2f, 3.0f, 1.6f, 2.6f, 3.2f, 1.8f, 2.8f };
            float x = MinX;
            for (int i = 0; x < 56f; i++)
            {
                float w = Mathf.Min(6f + (i * 7 % 5), 56f - x);
                float h = wallHeights[i % wallHeights.Length];
                float z = FloorDepth / 2f + 0.5f + (i % 3) * 0.6f;
                SandboxSceneBuilder.Decor("BackWall_" + (i + 1), backdrop, new Vector3(x + w / 2f, h / 2f - 0.5f, z), new Vector3(w, h, 1f), PanelDark);
                SandboxSceneBuilder.Decor("Trim_" + (i + 1), backdrop, new Vector3(x + w / 2f, h - 0.6f, z - 0.52f), new Vector3(w - 0.4f, 0.08f, 0.05f), strips[i % strips.Length]);
                x += w;
            }
            Rails(backdrop, 56f, 80f, RoofA);
            Rails(backdrop, 84.5f, 118f, RoofB);
            Rails(backdrop, 118f, MaxX, RoofC);
            var skyline = SkylineBuilder.Build(new Vector3(76f, 14f, 100f), new Vector2(250f, 36f));
            skyline.transform.SetParent(backdrop, true);

            // ---- Props: story, guidance lights, rooftop clutter ----
            var props = Group("Props", level);
            var story = Group("VillainsTrail", props);
            Prop("Lootbox", story, new Vector3(6f, 0.55f, 1.2f), new Vector3(0f, 160f, 90f)); // knocked over
            Prop("Lootbox", story, new Vector3(7.3f, 0f, 2f), new Vector3(0f, 200f, 0f));
            Prop("Fence", story, new Vector3(10.5f, 0.1f, 1.6f), new Vector3(0f, 150f, 82f)); // smashed flat
            Prop("Fence", story, new Vector3(12f, 0f, 2.4f), new Vector3(0f, 180f, 12f));
            Prop("Sign_Corner_Hazard", story, new Vector3(9f, 0.02f, 0.6f), new Vector3(0f, 205f, 0f));

            var lamps = Group("Lamps", props);
            // Pink lamps light fights; cyan lamps mark each way up (the critical path).
            Lamp(lamps, 4f, 0f, LampPink);
            Lamp(lamps, 30f, 0f, LampPink);
            Lamp(lamps, 43f, 0f, LampCyan, 7f);
            Lamp(lamps, 62f, RoofA, LampPink);
            Lamp(lamps, 79f, RoofA, LampCyan, 6f);
            Lamp(lamps, 104f, RoofB, LampPink);
            Lamp(lamps, 111f, RoofB, LampCyan, 7f);
            Lamp(lamps, 122f, RoofC, LampPink);

            var signs = Group("Signs", props);
            Prop("Sign_1", signs, new Vector3(20f, 4.6f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f));
            Prop("Sign_3", signs, new Vector3(38f, 4.2f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f));
            Prop("Sign_Corner_Hazard", signs, new Vector3(79.2f, RoofA + 0.02f, 0.6f), new Vector3(0f, 180f, 0f)); // gap edge
            Prop("Sign_Corner_Hazard", signs, new Vector3(85.4f, RoofB + 0.02f, 0.6f), new Vector3(0f, 270f, 0f));
            Prop("Sign_2", signs, new Vector3(90f, RoofB + 3.8f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f));
            // The landmark: a big sign over George's roof, lit magenta, visible from Roof B on.
            var landmark = Prop("Sign_4", signs, new Vector3(136f, RoofC + 5.5f, FloorDepth / 2f - 0.2f), new Vector3(0f, 180f, 0f), 2.6f);
            Prop("Sign_1", signs, new Vector3(141f, RoofC + 4.2f, FloorDepth / 2f - 0.2f), new Vector3(0f, 180f, 0f), 2.2f);
            PointLight(landmark != null ? landmark.transform : signs, new Vector3(137f, RoofC + 4.5f, 0.5f), BuilderUtils.Hex("#FF2BD6"), 12f, 7f);

            var clutter = Group("Rooftops", props);
            Prop("AC_Stacked", clutter, new Vector3(60f, RoofA, 2.2f), new Vector3(0f, 180f, 0f));
            Prop("Antenna_1", clutter, new Vector3(72f, RoofA, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("AC", clutter, new Vector3(89f, RoofB, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("Pipe_1", clutter, new Vector3(108f, RoofB + 0.2f, 2.6f), new Vector3(0f, 180f, 0f));
            Prop("Antenna_2", clutter, new Vector3(99f, BlockB, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("TV_1", clutter, new Vector3(128f, RoofC, 2.4f), new Vector3(0f, 180f, 0f));
            Prop("AC_Side", clutter, new Vector3(148f, RoofC, 2.5f), new Vector3(0f, 180f, 0f));

            // ---- Pick-ups ----
            var pickups = Group("Pickups", level);
            PlacedPack(pickups, "Health_OptionalLedge", new Vector3(51.8f, 8.8f, 0f));
            PlacedPack(pickups, "Health_BeforeBoss", new Vector3(114.5f, RoofB + 0.8f, 0f));

            // ---- Fights (enemies patrol in view; gates close once the player is inside) ----
            var fights = Group("Fights", level);
            var e1 = Fight("E1_Street", fights, 0f, new[] { 16f, 42f }, 16f, 42f, 20f, 38f,
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(28f, 0f, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(36f, 0f, 0f)));
            var e2 = Fight("E2_RoofA", fights, RoofA, new[] { 58f, 80f }, 56f, 82f, 61f, 77f,
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(68f, RoofA, 0f)),
                (Grunts + "Mike's Grunt 1.prefab", new Vector3(75f, RoofA, 0f)));
            var e3 = Fight("E3_RoofB", fights, RoofB, new[] { 86.5f, 111.5f }, 84f, 114f, 89f, 109f,
                (Grunts + "George's Grunt 1.prefab", new Vector3(92f, RoofB, 0f)),
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(98.5f, BlockB, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(106f, RoofB, 0f)));
            var e4 = Fight("E4_BossGeorge", fights, RoofC, new[] { 121f }, 118f, MaxX, 124f, 148f,
                (BossGeorge, new Vector3(146f, RoofC, 0f)));

            // ---- Exit: the only lit door on Roof C (opens after the boss) ----
            var exit = Exit(level, "Stage2", new Vector3(151.5f, RoofC, 0f));

            // ---- Systems; Ze drops in from above the view (the tutorial's hop down lands here) ----
            Systems(MinX, MaxX, 3.6f, 14f, new Vector3(6f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(2f, 9f, 0f),
                new[] { e1, e2, e3, e4 }, exit, Title);
            AddGeorgeIntro();
            Save(scene, ScenePath);
        }

        // ---------- Features added to the open scene ----------

        /// <summary>The stage's name on black before the level is revealed; Ze is held above the level until it fades.</summary>
        [MenuItem("NRB/Stage 1/Add Title Card")]
        public static void AddTitleCardMenu()
        {
            AddTitleCard(Title);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[NRB] Stage 1 title card: " + Title);
        }

        /// <summary>Adds George's pre-fight talk to the open Stage 1 scene without touching anything else.</summary>
        [MenuItem("NRB/Stage 1/Add George Intro")]
        public static void AddGeorgeIntroMenu()
        {
            if (AddGeorgeIntro()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>
        /// George waits dormant until he's 30% into the screen, then "Soo, you got through our grunts?" / "It's just
        /// level 1 bruh!" / Ze "..." (developer lines 2026-12-02), then the fight starts. Makes the dialogue asset once
        /// (edit the lines there), adds a DialogueBox if the scene has none, makes the boss fight script-started.
        /// </summary>
        internal static bool AddGeorgeIntro()
        {
            if (Object.FindAnyObjectByType<BossIntroCutscene>(FindObjectsInactive.Include) != null)
            {
                Debug.Log("[NRB] George's intro is already in the scene.");
                return false;
            }
            var fightGo = GameObject.Find("Level/Fights/E4_BossGeorge");
            var fight = fightGo != null ? fightGo.GetComponent<Encounter>() : null;
            var george = fightGo != null ? fightGo.GetComponentInChildren<EnemyController>(true) : null;
            if (fight == null || george == null)
            {
                Debug.LogError("[NRB] Couldn't find Level/Fights/E4_BossGeorge with George under it.");
                return false;
            }

            var dormant = george.GetComponent<DormantEnemy>();
            if (dormant == null) dormant = george.gameObject.AddComponent<DormantEnemy>();
            BuilderUtils.SetRef(dormant, "visual", george.transform.Find("Visual"));
            var fightSo = new SerializedObject(fight);
            fightSo.FindProperty("beginOnEnter").boolValue = false;
            fightSo.ApplyModifiedPropertiesWithoutUndo();

            var box = Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            if (box == null)
            {
                var boxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoryBuilder.DialogueBoxPrefabPath);
                if (boxPrefab != null) box = ((GameObject)PrefabUtility.InstantiatePrefab(boxPrefab)).GetComponent<DialogueBox>();
            }

            var lines = AssetDatabase.LoadAssetAtPath<DialogueSequence>(GeorgeIntroPath);
            if (lines == null)
            {
                var georgeSpeaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>("Assets/_Project/Data/Story/Speakers/Speaker_George.asset");
                var ze = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>("Assets/_Project/Data/Story/Speakers/Speaker_Player.asset");
                lines = ScriptableObject.CreateInstance<DialogueSequence>();
                lines.EditorSetLines(new[]
                {
                    new DialogueSequence.Line { speaker = georgeSpeaker, text = "Soo, you got through our grunts?" },
                    new DialogueSequence.Line { speaker = georgeSpeaker, text = "It's just level 1 bruh!" },
                    new DialogueSequence.Line { speaker = ze, text = "..." },
                });
                AssetDatabase.CreateAsset(lines, GeorgeIntroPath);
                AssetDatabase.SaveAssets();
            }

            var go = new GameObject("BossIntro_George");
            go.transform.SetParent(fightGo.transform, false);
            var intro = go.AddComponent<BossIntroCutscene>();
            BuilderUtils.SetRef(intro, "player", Object.FindAnyObjectByType<PlayerController>());
            BuilderUtils.SetRef(intro, "dialogue", box);
            BuilderUtils.SetRef(intro, "boss", dormant);
            BuilderUtils.SetRef(intro, "fight", fight);
            BuilderUtils.SetRef(intro, "lines", lines);
            Debug.Log("[NRB] Added George's intro (lines: " + GeorgeIntroPath + ").");
            return true;
        }
    }
}
