using UnityEditor;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage2.unity, the rooftops (developer design 2026-12-02: rooftops only, never the ground, several
    /// chasms you can fall through; Boss Mike with Chez, the legged friend bot, caged behind him; dialogues later).
    /// Design: docs/levels/stage2.md. Roofs at 0 and 2 m over a bottomless street; four chasms (falling in costs 10
    /// health and puts Kruft back at the edge; grunts that fall in die); fights at chasm edges for ring-outs.
    /// Shared pieces come from <see cref="StageBuildKit"/>.
    /// Created ONCE: "NRB/Build Stage 2 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage2SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage2.unity";
        /// <summary>Working title for the card; rename when the developer names the stage.</summary>
        public const string Title = "THE ROOFTOPS";
        // Developer's new Stage 2 track (2026-12-02); replaced section2.mp3.
        private const string MusicPath = "Assets/_Project/Audio/Music/section_2.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/section_2_BeatMap.asset";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string BossMike = "Assets/_Project/Prefabs/Boss_Mike.prefab";
        private const string BreakSoundPath = "Assets/_Project/Audio/SFX/SciFi/explosionCrunch_000.ogg";

        private const float MinX = -4f;
        private const float MaxX = 162f;
        private const float Bottom = -40f; // buildings reach far below the view: there is no ground level
        private const float FallDamage = 10f;
        private const float RoofHigh = 2f;

        [MenuItem("NRB/Build Stage 2 Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Stage 2 scene already exists; not overwriting your layout. Use 'Build Stage 2 Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Stage 2 Scene (overwrite)")]
        public static void Build()
        {
            var scene = Begin();
            var level = new GameObject("Level").transform;

            // ---- Roofs (tall tiled buildings; the gaps between them are the chasms) ----
            var structure = Group("Structure", level);
            Solid("Wall_Left", structure, MinX - 1f, MinX, Bottom, 18f);
            Solid("Wall_Right", structure, MaxX, MaxX + 1f, Bottom, 18f);
            Building("Roof_1", structure, MinX, 22f, 0f, Bottom);
            Building("Roof_2", structure, 24.2f, 54f, 0f, Bottom);
            Building("Roof_3", structure, 58.5f, 86f, RoofHigh, Bottom);
            Building("Roof_4", structure, 91f, 118f, 0f, Bottom);
            Building("Roof_5", structure, 122.5f, MaxX, 0f, Bottom);

            var platforms = Group("Platforms", structure);
            Platform("C2_Slab", platforms, 55.6f, 57f, 0.4f, struts: false);
            Platform("C4_Slab", platforms, 119.4f, 121f, 1f, struts: false);
            Platform("E3_Perch", platforms, 104f, 108f, 2.4f);
            Platform("Boss_Perch_L", platforms, 132f, 136f, 2.4f);
            Platform("Boss_Perch_R", platforms, 142f, 146f, 2.4f);

            // ---- Chasms: fall triggers, respawn on the near edge, hazard stripes ----
            var chasms = Group("Chasms", level);
            Chasm("C1", chasms, 22f, 24.2f, new Vector3(19.5f, 0.5f, 0f), FallDamage, 0f, 0f);
            Chasm("C2", chasms, 54f, 58.5f, new Vector3(51.5f, 0.5f, 0f), FallDamage, 0f, RoofHigh);
            Chasm("C3", chasms, 86f, 91f, new Vector3(83.5f, RoofHigh + 0.5f, 0f), FallDamage, RoofHigh, 0f);
            Chasm("C4", chasms, 118f, 122.5f, new Vector3(115.5f, 0.5f, 0f), FallDamage, 0f, 0f);

            // ---- Backdrop: rails, a dark mid-ground city, the skyline ----
            var backdrop = Group("Backdrop", level);
            Rails(backdrop, MinX, 22f, 0f);
            Rails(backdrop, 24.2f, 54f, 0f);
            Rails(backdrop, 58.5f, 86f, RoofHigh);
            Rails(backdrop, 91f, 118f, 0f);
            Rails(backdrop, 122.5f, 150f, 0f);
            var mid = Group("MidCity", backdrop);
            // Lower neighbouring roofs (tops -2..5 m): tall ones hid the skyline, low ones sell the height.
            float[] heights = { 3f, 5f, -1.5f, 4f, 1f, -2f, 4.5f, 2f, 5f, 0f };
            float x = MinX - 12f;
            for (int i = 0; x < MaxX + 12f; i++)
            {
                float w = 8f + (i * 5 % 4) * 1.5f;
                float h = heights[i % heights.Length];
                float z = 24f + (i % 3) * 5f;
                SandboxSceneBuilder.Decor("Block_" + (i + 1), mid, new Vector3(x + w / 2f, (Bottom + h) / 2f, z), new Vector3(w, h - Bottom, 4f), PanelDark);
                x += w + 2f + (i % 2) * 3f;
            }
            var skyline = SkylineBuilder.Build(new Vector3(80f, 12f, 100f), new Vector2(260f, 36f));
            skyline.transform.SetParent(backdrop, true);

            // ---- Props ----
            var props = Group("Props", level);
            var lamps = Group("Lamps", props);
            // Cyan at every launch edge (the way on), pink over fights.
            Lamp(lamps, 20.5f, 0f, LampCyan, 6f);
            Lamp(lamps, 38f, 0f, LampPink);
            Lamp(lamps, 52.5f, 0f, LampCyan, 6f);
            Lamp(lamps, 72f, RoofHigh, LampPink);
            Lamp(lamps, 84.5f, RoofHigh, LampCyan, 6f);
            Lamp(lamps, 104f, 0f, LampPink);
            Lamp(lamps, 116.5f, 0f, LampCyan, 6f);
            Lamp(lamps, 138f, 0f, LampPink);

            var clutter = Group("Rooftops", props);
            Prop("AC_Stacked", clutter, new Vector3(8f, 0f, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("Antenna_1", clutter, new Vector3(14f, 0f, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("AC", clutter, new Vector3(32f, 0f, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("Tank", clutter, new Vector3(45f, 0.7f, 2.3f), new Vector3(0f, 0f, 0f));
            Prop("Antenna_2", clutter, new Vector3(66f, RoofHigh, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("AC_Side", clutter, new Vector3(78f, RoofHigh, 2.5f), new Vector3(0f, 180f, 0f));
            Prop("Computer_Large", clutter, new Vector3(97f, 0f, 2.4f), new Vector3(0f, 180f, 0f));
            Prop("Pipe_2", clutter, new Vector3(111f, 0.2f, 2.6f), new Vector3(0f, 180f, 0f));
            Prop("TV_2", clutter, new Vector3(128f, 0f, 2.5f), new Vector3(0f, 180f, 0f));
            var signs = Group("Signs", props);
            Prop("Sign_2", signs, new Vector3(36f, 4.5f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f), 1.4f);
            Prop("Sign_3", signs, new Vector3(75f, 6.5f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f), 1.4f);
            Prop("Sign_1", signs, new Vector3(108f, 5f, FloorDepth / 2f - 0.1f), new Vector3(0f, 180f, 0f), 1.4f);
            Prop("Sign_4", signs, new Vector3(150f, 6f, FloorDepth / 2f - 0.2f), new Vector3(0f, 180f, 0f), 2.2f);

            // ---- Chez in a cage behind Mike ----
            BuildCage(level, 156.5f, 0f);

            // ---- Pick-ups ----
            var pickups = Group("Pickups", level);
            PlacedPack(pickups, "Health_AfterC3", new Vector3(92.5f, 0.8f, 0f));
            PlacedPack(pickups, "Health_BeforeBoss", new Vector3(123.6f, 0.8f, 0f));

            // ---- Fights: the chasm side has no gate (ring-outs) ----
            var fights = Group("Fights", level);
            var e1 = Fight("E1_RoofEdge", fights, 0f, new[] { 27f }, 24.2f, 58.5f, 30f, 48f,
                (Grunts + "Stan's Grunt 2.prefab", new Vector3(40f, 0f, 0f)),
                (Grunts + "Stan's Grunt 2.prefab", new Vector3(49f, 0f, 0f)));
            var e2 = Fight("E2_HighRoof", fights, RoofHigh, new[] { 60.5f }, 57f, 90f, 63f, 82f,
                (Grunts + "Leela's Grunt 2.prefab", new Vector3(72f, RoofHigh, 0f)),
                (Grunts + "George's Grunt 2.prefab", new Vector3(81f, RoofHigh, 0f)));
            var e3 = Fight("E3_BetweenGaps", fights, 0f, new[] { 93.5f }, 91f, 122.5f, 96f, 114f,
                (Grunts + "Mike's Grunt 2.prefab", new Vector3(101f, 0f, 0f)),
                (Grunts + "Stan's Grunt 2.prefab", new Vector3(108f, 0f, 0f)),
                (Grunts + "Leela's Grunt 2.prefab", new Vector3(114f, 0f, 0f)));
            var e4 = Fight("E4_BossMike", fights, 0f, new[] { 124.5f }, 122.5f, MaxX, 127f, 152f,
                (BossMike, new Vector3(148f, 0f, 0f)));

            var exit = Exit(level, "Stage3", new Vector3(160.3f, 0f, 0f));

            Systems(MinX, MaxX, 3.6f, 8f, new Vector3(6f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(2f, 9f, 0f),
                new[] { e1, e2, e3, e4 }, exit, Title);
            WalkInEntrance(EntranceX, 0f, WalkInToX);
            AddStory();
            Save(scene, ScenePath);
        }

        // Kruft walks in through a door on the left wall (developer, 2026-12-02: no drop into Stage 2).
        private const float EntranceX = -2.6f;
        private const float WalkInToX = 3f;

        /// <summary>
        /// Stage 2's script (developer, 2026-12-02): Kruft's opening line after walking in; Mike's pre-fight talk with
        /// Chez; after Mike falls, the cage bursts, Chez and Kruft meet and talk. Adds only what's missing to the open scene.
        /// </summary>
        [MenuItem("NRB/Stage 2/Add Story")]
        public static void AddStoryMenu()
        {
            AddStory();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }

        internal static void AddStory()
        {
            AddLinesCutscene("Opening", Lines("Stage2_Opening",
                ("Speaker_Player", "Are rooftops a cool hangout zone for mechs?")), "openingScene");

            AddBossIntro("Level/Fights/E4_BossMike", "BossIntro_Mike", Lines("Stage2_Mike_Intro",
                ("Speaker_Mike", "I am never giving up this little cheese!"),
                ("Speaker_LeggedBot", "My name is Chez!"),
                ("Speaker_LeggedBot", "Master! Help!")));

            if (GameObject.Find("Story/Rescue_Chez") != null) return;
            var cage = GameObject.Find("Level/Cage_Chez");
            if (cage == null)
            {
                Debug.LogError("[NRB] No Level/Cage_Chez in the scene; the rescue needs it.");
                return;
            }
            var rescueLines = Lines("Stage2_Rescue",
                ("Speaker_LeggedBot", "Master! They were gonna make me pick up their dirty socks"),
                ("Speaker_Player", "(You don't even have hands)"),
                ("Speaker_Player", "Time to find Mackie. Let's go!"));
            var go = new GameObject("Rescue_Chez");
            go.transform.SetParent(StoryRoot(), false);
            var rescue = go.AddComponent<NeonRhythmBrawl.Story.CageRescueCutscene>();
            WireCutscene(rescue, rescueLines);
            BuilderUtils.SetRef(rescue, "bossLines", MikeDefeatLines());
            var chez = cage.GetComponentInChildren<NeonRhythmBrawl.Friends.FriendBot>(true);
            BuilderUtils.SetRef(rescue, "chez", chez);
            BuilderUtils.SetRef(rescue, "follower", AddFollower(chez, false));
            var parts = new System.Collections.Generic.List<Object>();
            foreach (var partName in new[] { "Bars", "Lid", "LidStrip" })
            {
                var part = cage.transform.Find(partName);
                if (part != null) parts.Add(part);
            }
            BuilderUtils.SetRefArray(rescue, "cageParts", parts.ToArray());
            BuilderUtils.SetRef(rescue, "cageLight", cage.GetComponentInChildren<Light>(true));
            BuilderUtils.SetRef(rescue, "breakSound", AssetDatabase.LoadAssetAtPath<AudioClip>(BreakSoundPath));
            var director = Object.FindAnyObjectByType<NeonRhythmBrawl.Level.StageDirector>(FindObjectsInactive.Include);
            if (director != null) BuilderUtils.SetRef(director, "bossOutro", rescue);
        }

        private static NeonRhythmBrawl.Story.DialogueSequence MikeDefeatLines() =>
            Lines("Stage2_Mike_Defeated", ("Speaker_Mike", "So many socks.."));

        /// <summary>Mike's last words, "So many socks.." (developer line 2026-12-02), at the start of the rescue.</summary>
        [MenuItem("NRB/Stage 2/Add Mike Defeat Line")]
        public static void AddMikeDefeatMenu()
        {
            var rescue = Object.FindAnyObjectByType<NeonRhythmBrawl.Story.CageRescueCutscene>(FindObjectsInactive.Include);
            if (rescue == null)
            {
                Debug.LogError("[NRB] No Rescue_Chez scene (NRB/Stage 2/Add Story).");
                return;
            }
            BuilderUtils.SetRef(rescue, "bossLines", MikeDefeatLines());
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("[NRB] Mike's defeat line added.");
        }

        /// <summary>Chez follows Kruft after the rescue (FriendFollower on him, switched on by the rescue scene).</summary>
        [MenuItem("NRB/Stage 2/Add Chez Follower")]
        public static void AddChezFollowerMenu()
        {
            var cage = GameObject.Find("Level/Cage_Chez");
            var chez = cage != null ? cage.GetComponentInChildren<NeonRhythmBrawl.Friends.FriendBot>(true) : null;
            var rescue = Object.FindAnyObjectByType<NeonRhythmBrawl.Story.CageRescueCutscene>(FindObjectsInactive.Include);
            if (chez == null || rescue == null)
            {
                Debug.LogError("[NRB] Needs Level/Cage_Chez with Chez and the Rescue_Chez scene (NRB/Stage 2/Add Story).");
                return;
            }
            BuilderUtils.SetRef(rescue, "follower", AddFollower(chez, false));
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("[NRB] Chez will follow Kruft after the rescue.");
        }

        [MenuItem("NRB/Stage 2/Use Walk-In Entrance")]
        public static void WalkInEntranceMenu()
        {
            if (WalkInEntrance(EntranceX, 0f, WalkInToX))
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }

        /// <summary>
        /// Chez (FriendBot_Legs) in a cage of thin bars with a lid, behind the play plane (z 1-3) so fights pass in front;
        /// a magenta light inside picks him out. (The kit's Fence pieces are solid panels and hid him.)
        /// </summary>
        private static void BuildCage(Transform parent, float cx, float floorY)
        {
            var root = Group("Cage_Chez", parent);
            const float zFront = 1.0f, zBack = 3.0f, half = 1.2f, height = 2.1f, spacing = 0.3f;
            var barMat = BuilderUtils.GetOrCreateMaterial("M_Cage_Bars", BuilderUtils.Hex("#3A3D48"), BuilderUtils.Hex("#FF2BD6") * 0.25f);
            FriendBot(root, "FriendBot_Legs", new Vector3(cx, floorY, 2f), -1);
            var bars = Group("Bars", root);
            for (float bx = -half; bx <= half + 0.001f; bx += spacing)
            {
                SandboxSceneBuilder.Decor("Front", bars, new Vector3(cx + bx, floorY + height / 2f, zFront), new Vector3(0.05f, height, 0.05f), barMat);
                SandboxSceneBuilder.Decor("Back", bars, new Vector3(cx + bx, floorY + height / 2f, zBack), new Vector3(0.05f, height, 0.05f), barMat);
            }
            for (float bz = zFront + spacing; bz < zBack - 0.05f; bz += spacing)
            {
                SandboxSceneBuilder.Decor("Side", bars, new Vector3(cx - half, floorY + height / 2f, bz), new Vector3(0.05f, height, 0.05f), barMat);
                SandboxSceneBuilder.Decor("Side", bars, new Vector3(cx + half, floorY + height / 2f, bz), new Vector3(0.05f, height, 0.05f), barMat);
            }
            SandboxSceneBuilder.Decor("Base", root, new Vector3(cx, floorY + 0.05f, 2f), new Vector3(2.5f, 0.1f, 2.1f), PanelDark);
            SandboxSceneBuilder.Decor("Lid", root, new Vector3(cx, floorY + height + 0.06f, 2f), new Vector3(2.5f, 0.12f, 2.1f), PanelDark);
            SandboxSceneBuilder.Decor("LidStrip", root, new Vector3(cx, floorY + height, zFront - 0.06f), new Vector3(2.5f, 0.05f, 0.04f), MagentaStrip);
            PointLight(root, new Vector3(cx, floorY + 1.6f, 1.4f), BuilderUtils.Hex("#FF2BD6"), 4.5f, 4f);
        }
    }
}
