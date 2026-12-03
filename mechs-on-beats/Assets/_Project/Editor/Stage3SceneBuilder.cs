using UnityEditor;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Story;
using UnityEditor.SceneManagement;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage3.unity, the factory (designed 2026-12-02 with the level-designer skill; design doc
    /// docs/levels/stage3.md). Indoors, two levels (floor, 6 m mezzanine), and the stage's mechanic: flame vents that
    /// burst ON THE BEAT (Level/FlameVent), met alone first, then in fights, then as a rolling wave on the assembly
    /// line. Fights: loading bay, mezzanine, assembly line, Boss Stan. Kruft walks in with Chez following.
    /// Created ONCE: "NRB/Build Stage 3 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage3SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage3.unity";
        /// <summary>Working title for the card; rename when the developer names the stage.</summary>
        public const string Title = "THE FACTORY";
        private const string MusicPath = "Assets/_Project/Audio/Music/background_1.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/background_1_BeatMap.asset";
        private const string Backdrop = "Assets/_Project/Art/Background/bg_factory.png";
        private const string BackdropMat = "Assets/_Project/Art/Materials/M_Backdrop_Factory.mat";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string BossStan = "Assets/_Project/Prefabs/Boss_Stan.prefab";

        private const float MinX = -4f;
        private const float MaxX = 160f;
        private const float EntranceX = -2.6f;
        private const float Mezzanine = 6f;
        private const float PerchOverFire = 3.6f; // the fire column is 3.2 m tall

        [MenuItem("NRB/Build Stage 3 Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Stage 3 scene already exists; not overwriting it. Use 'Build Stage 3 Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Stage 3 Scene (overwrite)")]
        public static void Build()
        {
            var scene = Begin();
            var level = new GameObject("Level").transform;
            IndoorHall(level, MinX, MaxX, "FactoryWall", Backdrop, BackdropMat, new Color(1f, 0.85f, 0.65f),
                floorFromTop: 0.733f, tint: 1.25f, beatPulse: 0f);
            var structure = level.Find("Structure");

            Building("MachineStep_1", structure, 46f, 50f, 2f);
            Building("MachineStep_2", structure, 50f, 54f, 4f);
            Building("Mezzanine", structure, 56f, 92f, Mezzanine);

            var platforms = Group("Platforms", structure);
            Platform("E1_Perch", platforms, 29f, 33f, PerchOverFire);
            Platform("Optional_HealthShelf", platforms, 44f, 47.5f, 6.4f);
            Platform("Mezzanine_Step", platforms, 54f, 56.5f, 5f, struts: false);
            Platform("E2_Perch", platforms, 72f, 76f, Mezzanine + 2.6f);
            Platform("E3_Perch_L", platforms, 104f, 108f, PerchOverFire);
            Platform("E3_Perch_R", platforms, 116f, 120f, PerchOverFire);
            Platform("Boss_Perch", platforms, 143f, 147f, PerchOverFire);

            var vents = Group("FlameVents", level);
            Vent(vents, "V1_Lesson", 9f, 0f, 4, 0);
            Vent(vents, "V2_LoadingBay", 31f, 0f, 4, 2);
            Vent(vents, "V3_Mezzanine", 67f, Mezzanine, 2, 0);
            Vent(vents, "V4_Mezzanine", 82f, Mezzanine, 2, 1);
            Vent(vents, "V5_Line", 106f, 0f, 4, 0); // the assembly line wave: beats 1, 2, 3
            Vent(vents, "V6_Line", 112f, 0f, 4, 1);
            Vent(vents, "V7_Line", 118f, 0f, 4, 2);
            Vent(vents, "V8_Boss", 139f, 0f, 8, 0);
            Vent(vents, "V9_Boss", 151f, 0f, 8, 4);

            var props = Group("Props", level);
            Prop("Lootbox", props, new Vector3(18f, 0f, 2.2f), new Vector3(0f, 170f, 0f));
            Prop("Lootbox", props, new Vector3(19.2f, 0f, 2.4f), new Vector3(0f, 200f, 0f));
            Prop("Tank", props, new Vector3(38f, 0.7f, 2.3f), new Vector3(0f, 0f, 0f));
            Prop("AC_Stacked", props, new Vector3(62f, Mezzanine, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("Computer_Large", props, new Vector3(86f, Mezzanine, 2.4f), new Vector3(0f, 180f, 0f));
            Prop("Pipe_2", props, new Vector3(110f, 0.3f, 2.6f), new Vector3(0f, 180f, 0f));
            Prop("Tank", props, new Vector3(155f, 0.7f, 2.3f), new Vector3(0f, 0f, 0f));
            Rails(props, 56f, 92f, Mezzanine);
            var guide = Group("GuideLights", level);
            PointLight(guide, new Vector3(45f, 2.5f, 0.8f), LampCyan, 7f, 5f);
            PointLight(guide, new Vector3(92.5f, 7f, 0.8f), LampCyan, 7f, 5f);

            var pickups = Group("Pickups", level);
            PlacedPack(pickups, "Health_OptionalShelf", new Vector3(45.7f, 7.2f, 0f));
            PlacedPack(pickups, "Health_AfterMezzanine", new Vector3(95f, 0.8f, 0f));
            PlacedPack(pickups, "Health_BeforeBoss", new Vector3(131.5f, 0.8f, 0f));

            var fights = Group("Fights", level);
            var e1 = Fight("E1_LoadingBay", fights, 0f, new[] { 15f, 42f }, 15f, 42f, 19f, 39f,
                (Grunts + "Stan's Grunt 3.prefab", new Vector3(30f, 0f, 0f)),
                (Grunts + "George's Grunt 3.prefab", new Vector3(37f, 0f, 0f)));
            var e2 = Fight("E2_Mezzanine", fights, Mezzanine, new[] { 58f, 90f }, 56f, 92f, 61f, 87f,
                (Grunts + "Leela's Grunt 3.prefab", new Vector3(73f, Mezzanine, 0f)),
                (Grunts + "Mike's Grunt 3.prefab", new Vector3(85f, Mezzanine, 0f)));
            var e3 = Fight("E3_AssemblyLine", fights, 0f, new[] { 97f, 130f }, 96f, 131f, 100f, 127f,
                (Grunts + "Stan's Grunt 3.prefab", new Vector3(109f, 0f, 0f)),
                (Grunts + "Leela's Grunt 3.prefab", new Vector3(115f, 0f, 0f)),
                (Grunts + "George's Grunt 3.prefab", new Vector3(124f, 0f, 0f)));
            var e4 = Fight("E4_BossStan", fights, 0f, new[] { 133f }, 131f, MaxX, 136f, 156f,
                (BossStan, new Vector3(152f, 0f, 0f)));

            var exit = Exit(level, "Stage4", new Vector3(MaxX - 1.7f, 0f, 0f));
            Systems(MinX, MaxX, 3.6f, 11f, new Vector3(4f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(EntranceX, 0.05f, 0f),
                new[] { e1, e2, e3, e4 }, exit, Title);
            WalkInEntrance(EntranceX, 0f, 3f);

            var chez = FriendBot(level, "FriendBot_Legs", new Vector3(EntranceX - 0.8f, 0f, 0.6f), 1);
            AddFollower(chez, true);
            AddStanIntro();
            CloseBossVents();
            AddStanDefeat();
            Save(scene, ScenePath);
        }

        /// <summary>Stan, beaten: "(Is Chez a type of French cheese..??)" (developer line 2026-12-03; a thought), before the GO.</summary>
        [MenuItem("NRB/Stage 3/Add Stan Defeat Line")]
        public static void AddStanDefeatMenu()
        {
            if (AddStanDefeat()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        internal static bool AddStanDefeat()
        {
            var lines = Lines("Stage3_Stan_Defeated", ("Speaker_Stan", "(Is Chez a type of French cheese..??)"));
            return AddLinesCutscene("Stan_Defeated", lines, "bossOutro") != null;
        }

        /// <summary>
        /// The boss arena's vents (V8, V9) stay shut until Stan's talk ends, then open as the fight starts
        /// (developer 2026-12-03). Edits the open Stage 3 scene only; safe to run again.
        /// </summary>
        [MenuItem("NRB/Stage 3/Close Boss Vents Until Fight")]
        public static void CloseBossVentsMenu()
        {
            if (CloseBossVents()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        internal static bool CloseBossVents()
        {
            var introGo = GameObject.Find("Level/Fights/E4_BossStan/BossIntro_Stan");
            var intro = introGo != null ? introGo.GetComponent<BossIntroCutscene>() : null;
            if (intro == null)
            {
                Debug.LogError("[NRB] Couldn't find Stan's intro (Level/Fights/E4_BossStan/BossIntro_Stan). Run NRB/Stage 3/Add Stan Intro first.");
                return false;
            }
            var vents = new System.Collections.Generic.List<FlameVent>();
            foreach (var path in new[] { "Level/FlameVents/V8_Boss", "Level/FlameVents/V9_Boss" })
            {
                var go = GameObject.Find(path);
                var vent = go != null ? go.GetComponent<FlameVent>() : null;
                if (vent == null) { Debug.LogWarning("[NRB] No vent at " + path + "."); continue; }
                var vso = new SerializedObject(vent);
                vso.FindProperty("startsClosed").boolValue = true;
                vso.ApplyModifiedProperties();
                vents.Add(vent);
            }
            if (vents.Count == 0) return false;
            var so = new SerializedObject(intro);
            var list = so.FindProperty("ventsToOpen");
            list.arraySize = vents.Count;
            for (int i = 0; i < vents.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = vents[i];
            so.ApplyModifiedProperties();
            Debug.Log("[NRB] Boss vents closed until Stan's fight starts (" + vents.Count + ").");
            return true;
        }

        /// <summary>Adds Stan's pre-fight talk to the open Stage 3 scene without touching anything else.</summary>
        [MenuItem("NRB/Stage 3/Add Stan Intro")]
        public static void AddStanIntroMenu()
        {
            if (AddStanIntro()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>
        /// Stan waits dormant until he's 30% into the screen, then "Huh! So you already got through George and Mike?" /
        /// "Doesn't matter.. this is where you'll respawn 50 times!" (developer lines 2026-12-02), then the fight starts.
        /// </summary>
        internal static bool AddStanIntro()
        {
            var lines = Lines("Stage3_Stan_Intro",
                ("Speaker_Stan", "Huh! So you already got through George and Mike?"),
                ("Speaker_Stan", "Doesn't matter.. this is where you'll respawn 50 times!"));
            return AddBossIntro("Level/Fights/E4_BossStan", "BossIntro_Stan", lines) != null;
        }
    }
}
