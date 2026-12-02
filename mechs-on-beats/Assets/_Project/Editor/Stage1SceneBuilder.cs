using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.Story;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage1.unity, "The Neon Mile". The design (intent, encounters, pacing, readability) lives in
    /// docs/levels/stage1.md; this is its blockout. Street → climb → Roof A → running-jump gap → split-level Roof B →
    /// climb → Roof C (Boss George) → exit door, rising from 0 to 10 m. Every step up ≤ 2.2 m (jump 3.2 m; across
    /// ~3 m walking, ~5.9 m running), no death pits. Surfaces: the developer's metal panel tile
    /// (Art/Textures/Level/metal_panel_tile.png) on <c>NeonTiled</c> (box-mapped, 4 m per tile); one-way platforms
    /// wear the Cyberpunk kit's platform models over exact invisible colliders.
    /// Created ONCE: "NRB/Build Stage 1 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage1SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage1.unity";
        private const string MusicPath = "Assets/_Project/Audio/Music/section3.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/section3_BeatMap.asset";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string BossGeorge = "Assets/_Project/Prefabs/Boss_George.prefab";
        private const string TilePath = "Assets/_Project/Art/Textures/Level/metal_panel_tile.png";
        private const string Kit = "Assets/_Project/Art/Props/Kit/";
        private const string GeorgeIntroPath = "Assets/_Project/Data/Story/Dialogue/Stage1_George_Intro.asset";

        private const float MinX = -4f;
        private const float MaxX = 154f;
        private const float FloorDepth = 6f;
        private const float GateHeight = 9f;
        private const float CameraDistance = 24f;
        private const float CameraPitch = 3f;

        // Roof heights (gameplay-critical: see docs/levels/stage1.md before changing).
        private const float RoofA = 6f, RoofB = 6f, BlockB = 8.2f, RoofC = 10f;

        private static readonly Color LampPink = new Color(1f, 0.54f, 0.9f);
        private static readonly Color LampCyan = new Color(0.62f, 0.96f, 1f);

        private static int ground, oneWay;
        private static Material panelMat, cyanStrip;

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
            EditorSceneManager.SaveOpenScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ground = LayerMask.NameToLayer("Ground");
            oneWay = LayerMask.NameToLayer("OneWay");

            panelMat = GetOrCreatePanelMaterial("M_Level_MetalPanel", new Color(0.8f, 0.8f, 0.85f), 4f);
            var wallMat = GetOrCreatePanelMaterial("M_Level_MetalPanel_Dark", new Color(0.4f, 0.38f, 0.5f), 3f);
            cyanStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripCyan", Color.black, BuilderUtils.Hex("#00F0FF") * 3f);
            var magentaStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripMagenta", Color.black, BuilderUtils.Hex("#FF2BD6") * 3f);
            var violetStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripViolet", Color.black, BuilderUtils.Hex("#8A5CFF") * 3f);
            var gateMat = BuilderUtils.GetOrCreateMaterial("M_Street_Gate", BuilderUtils.Hex("#3A0B33"), BuilderUtils.Hex("#FF2BD6") * 2f);

            var level = new GameObject("Level").transform;

            // ---- Solid structure (Ground layer, tiled metal) ----
            var structure = Group("Structure", level);
            float midX = (MinX + MaxX) / 2f, length = MaxX - MinX;
            // 4 m deep so its front face fills the bottom of the screen.
            Solid("Street", structure, MinX, MaxX, -4f, 0f);
            SandboxSceneBuilder.Decor("Strip_Curb", structure, new Vector3(midX, 0.02f, -FloorDepth / 2f - 0.01f), new Vector3(length, 0.05f, 0.05f), cyanStrip);
            Solid("Wall_Left", structure, MinX - 1f, MinX, 0f, 18f);
            Solid("Wall_Right", structure, MaxX, MaxX + 1f, 0f, 18f);
            Building("Building_A", structure, 56f, 80f, RoofA);
            Building("Building_B", structure, 84.5f, 118f, RoofB);
            Building("Block_B", structure, 96f, 101f, BlockB, RoofB);
            Building("Building_C", structure, 118f, MaxX, RoofC);

            // ---- One-way platforms (kit models over exact colliders) ----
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
            Material[] strips = { cyanStrip, magentaStrip, violetStrip };
            float[] wallHeights = { 2.2f, 3.0f, 1.6f, 2.6f, 3.2f, 1.8f, 2.8f };
            float x = MinX;
            for (int i = 0; x < 56f; i++)
            {
                float w = Mathf.Min(6f + (i * 7 % 5), 56f - x);
                float h = wallHeights[i % wallHeights.Length];
                float z = FloorDepth / 2f + 0.5f + (i % 3) * 0.6f;
                SandboxSceneBuilder.Decor("BackWall_" + (i + 1), backdrop, new Vector3(x + w / 2f, h / 2f - 0.5f, z), new Vector3(w, h, 1f), wallMat);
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
            var e1 = BuildEncounter("E1_Street", fights, gateMat, 0f, new[] { 16f, 42f }, 16f, 42f, 20f, 38f,
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(28f, 0f, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(36f, 0f, 0f)));
            var e2 = BuildEncounter("E2_RoofA", fights, gateMat, RoofA, new[] { 58f, 80f }, 56f, 82f, 61f, 77f,
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(68f, RoofA, 0f)),
                (Grunts + "Mike's Grunt 1.prefab", new Vector3(75f, RoofA, 0f)));
            var e3 = BuildEncounter("E3_RoofB", fights, gateMat, RoofB, new[] { 86.5f, 111.5f }, 84f, 114f, 89f, 109f,
                (Grunts + "George's Grunt 1.prefab", new Vector3(92f, RoofB, 0f)),
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(98.5f, BlockB, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(106f, RoofB, 0f)));
            var e4 = BuildEncounter("E4_BossGeorge", fights, gateMat, RoofC, new[] { 121f }, 118f, MaxX, 124f, 148f,
                (BossGeorge, new Vector3(146f, RoofC, 0f)));

            // ---- Exit: the only lit door on Roof C (opens after the boss) ----
            var exitGo = new GameObject("ExitToStage2");
            exitGo.transform.SetParent(level);
            exitGo.transform.position = new Vector3(151.5f, RoofC + 1.5f, 0f);
            var exitBox = exitGo.AddComponent<BoxCollider>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector3(2f, 3f, FloorDepth);
            var stageExit = exitGo.AddComponent<StageExit>();
            var exitSo = new SerializedObject(stageExit);
            exitSo.FindProperty("nextScene").stringValue = "Stage2";
            exitSo.ApplyModifiedPropertiesWithoutUndo();
            var door = Prop("Door", props, new Vector3(151.5f, RoofC, 2.9f), new Vector3(0f, 180f, 0f), 2.2f);
            PointLight(door != null ? door.transform : props, new Vector3(151.5f, RoofC + 3f, 1.2f), LampCyan, 9f, 6f);

            // ---- Systems ----
            var camera = SandboxSceneBuilder.BuildCamera();
            var follow = camera.GetComponent<CameraFollow>();
            var camSo = new SerializedObject(follow);
            camSo.FindProperty("offset").vector3Value = new Vector3(0f, 3f, -CameraDistance);
            camSo.FindProperty("arenaMinX").floatValue = MinX;
            camSo.FindProperty("arenaMaxX").floatValue = MaxX;
            camSo.FindProperty("minY").floatValue = 3.6f;
            camSo.FindProperty("maxY").floatValue = 14f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.SetPositionAndRotation(new Vector3(6f, 3.8f, -CameraDistance), Quaternion.Euler(CameraPitch, 0f, 0f));

            var sun = new GameObject("Directional Light");
            sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = BuilderUtils.Hex("#8C86FF");
            sunLight.intensity = 0.45f;
            sunLight.shadows = LightShadows.Soft;

            var clock = SandboxSceneBuilder.BuildBeatClock(MusicPath);
            var map = AssetDatabase.LoadAssetAtPath<BeatMap>(BeatMapPath);
            if (map == null) Debug.LogWarning("[NRB] No beat map at " + BeatMapPath + " (run NRB/Audio/Analyze Music Beats).");
            BuilderUtils.SetRef(clock, "beatMap", map);

            // Ze drops in from above the view: the tutorial's hop down lands here.
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(2f, 9f, 0f);
            SandboxSceneBuilder.BuildPlayer(spawn.transform.position, camera);
            SandboxSceneBuilder.BuildServices();
            SandboxSceneBuilder.BuildHUD();
            FxBuilder.AddSceneFx();
            MenuBuilder.AddPauseMenuToOpenScene();
            var packSpawner = Object.FindAnyObjectByType<NeonRhythmBrawl.Combat.HealthPackSpawner>();
            if (packSpawner != null)
            {
                var packSo = new SerializedObject(packSpawner);
                packSo.FindProperty("poolSize").intValue = 6; // 2 placed + on-beat finisher drops
                packSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var promptPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoryBuilder.PromptPrefabPath);
            TutorialPrompt prompt = null;
            if (promptPrefab != null) prompt = ((GameObject)PrefabUtility.InstantiatePrefab(promptPrefab)).GetComponent<TutorialPrompt>();

            var director = new GameObject("StageDirector").AddComponent<StageDirector>();
            BuilderUtils.SetRef(director, "player", Object.FindAnyObjectByType<PlayerController>());
            BuilderUtils.SetRef(director, "prompt", prompt);
            BuilderUtils.SetRefArray(director, "encounters", new Object[] { e1, e2, e3, e4 });
            BuilderUtils.SetRef(director, "exit", exitGo);

            AddGeorgeIntro();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BuilderUtils.Hex("#2A2650");

            BuilderUtils.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SandboxSceneBuilder.AddToBuildSettings(ScenePath);
            Debug.Log("[NRB] Built " + ScenePath);
        }

        // ---------- George's intro ----------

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

        // ---------- Materials ----------

        /// <summary>The developer's metal panel tile on NeonTiled (point filtered, repeating), tinted.</summary>
        private static Material GetOrCreatePanelMaterial(string name, Color tint, float tileSize)
        {
            var importer = AssetImporter.GetAtPath(TilePath) as TextureImporter;
            if (importer != null && (importer.filterMode != FilterMode.Point || importer.wrapMode != TextureWrapMode.Repeat))
            {
                importer.filterMode = FilterMode.Point; // pixel-art panels stay crisp when magnified
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            string path = "Assets/_Project/Art/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("NeonRhythmBrawl/NeonTiled"));
                AssetDatabase.CreateAsset(mat, path);
                // Tuned values live on the asset after this; only set them when it's first made.
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_TileSize", tileSize);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TilePath));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Geometry ----------

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>A solid tiled block spanning x0..x1, y0..y1, full depth (Ground layer).</summary>
        private static GameObject Solid(string name, Transform parent, float x0, float x1, float y0, float y1)
        {
            return SandboxSceneBuilder.Block(name, parent, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f),
                new Vector3(x1 - x0, y1 - y0, FloorDepth), panelMat, ground);
        }

        /// <summary>A building from <paramref name="baseY"/> up to its roof, with a neon roof edge.</summary>
        private static void Building(string name, Transform parent, float x0, float x1, float roofY, float baseY = 0f)
        {
            var root = Group(name, parent);
            Solid("Body", root, x0, x1, baseY, roofY);
            SandboxSceneBuilder.Decor("RoofEdge", root, new Vector3((x0 + x1) / 2f, roofY - 0.05f, -FloorDepth / 2f - 0.03f),
                new Vector3(x1 - x0, 0.08f, 0.05f), cyanStrip);
        }

        /// <summary>
        /// A one-way platform: an invisible collider exactly x0..x1 with its top at <paramref name="topY"/>, wearing
        /// the kit's flat slab (Platform_4x1_Empty, or Platform_2x1_Empty for small steps) stretched along X to fit,
        /// held up by two kit struts at the back. The kit's full Platform_4x1 hangs ~4 m of machinery under itself,
        /// which characters walking underneath would clip through, so only the slabs are used.
        /// </summary>
        private static void Platform(string name, Transform parent, float x0, float x1, float topY)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2f;
            var root = Group(name, parent);
            var col = SandboxSceneBuilder.Block("Collider", root, new Vector3(cx, topY - 0.125f, 0.5f), new Vector3(w, 0.25f, 2.5f), panelMat, oneWay);
            Object.DestroyImmediate(col.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(col.GetComponent<MeshFilter>());

            bool big = w >= 4f;
            // Measured at 1.6x: Platform_4x1_Empty is 6.18 wide, Platform_2x1_Empty 3.03; both tops 0.17 above origin.
            float modelWidth = big ? 6.18f : 3.03f;
            var model = Prop(big ? "Platform_4x1_Empty" : "Platform_2x1_Empty", root,
                new Vector3(cx, topY - 0.17f, 0.5f), new Vector3(0f, 180f, 0f));
            if (model != null)
            {
                var s = model.transform.localScale;
                model.transform.localScale = new Vector3(s.x * w / modelWidth, s.y, s.z);
            }
            // Struts behind the play plane (Support_Short is 3.54 tall at 1.6x, centred on its origin); any part
            // below the ground hides inside the solid street/roof.
            Prop("Support_Short", root, new Vector3(x0 + 0.3f, topY - 1.9f, 1.6f), new Vector3(0f, 180f, 0f));
            Prop("Support_Short", root, new Vector3(x1 - 0.3f, topY - 1.9f, 1.6f), new Vector3(0f, 0f, 0f));
        }

        private static void Rails(Transform parent, float x0, float x1, float y)
        {
            var group = Group("Rails", parent);
            for (float rx = x0 + 2f; rx < x1 - 1.5f; rx += 3.8f)
                Prop("Rail_Long", group, new Vector3(rx, y, 2.7f), new Vector3(0f, 180f, 0f));
        }

        /// <summary>A kit prop at 1.6× (×<paramref name="extraScale"/>), rotated by <paramref name="euler"/>.</summary>
        private static GameObject Prop(string kitName, Transform parent, Vector3 position, Vector3 euler, float extraScale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + kitName + ".fbx");
            if (asset == null)
            {
                Debug.LogWarning("[NRB] Missing kit prop " + kitName);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(euler) * go.transform.rotation;
            go.transform.localScale *= TutorialSceneBuilder.PropScale * extraScale;
            go.isStatic = true;
            return go;
        }

        private static void Lamp(Transform parent, float x, float floorY, Color color, float intensity = 5f)
        {
            var lamp = Prop("Light_Street_1", parent, new Vector3(x, floorY, 2.2f), new Vector3(0f, 180f, 0f));
            PointLight(lamp != null ? lamp.transform : parent, new Vector3(x, floorY + 4.6f, 1.2f), color, 10f, intensity);
        }

        private static void PointLight(Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(parent, true);
            lightGo.transform.position = position;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private static void PlacedPack(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.AddComponent<PlacedHealthPack>();
        }

        // ---------- Fights ----------

        /// <summary>
        /// One fight: gates at <paramref name="gateXs"/> standing on <paramref name="floorY"/> (switched off until it
        /// starts), a trigger between <paramref name="triggerMin"/> and <paramref name="triggerMax"/> (inside the gates,
        /// so the player is never caught in a closing gate), the camera locked to camMin..camMax, and its enemies,
        /// standing where they patrol.
        /// </summary>
        private static Encounter BuildEncounter(string name, Transform parent, Material gateMat, float floorY, float[] gateXs,
            float camMin, float camMax, float triggerMin, float triggerMax, params (string prefab, Vector3 pos)[] enemies)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = new Vector3((triggerMin + triggerMax) / 2f, floorY + 2f, 0f);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(triggerMax - triggerMin, 4f, FloorDepth);
            var encounter = root.AddComponent<Encounter>();

            var gates = new System.Collections.Generic.List<Object>();
            for (int i = 0; i < gateXs.Length; i++)
            {
                var gate = SandboxSceneBuilder.Block("Gate_" + (i + 1), root.transform, new Vector3(gateXs[i], floorY + GateHeight / 2f, 0f),
                    new Vector3(0.3f, GateHeight, FloorDepth), gateMat, ground);
                gate.isStatic = false; // switched on and off
                gate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                gate.SetActive(false);
                gates.Add(gate);
            }

            var list = new System.Collections.Generic.List<Object>();
            var group = Group("Enemies", root.transform);
            foreach (var (prefabPath, pos) in enemies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[NRB] Missing enemy prefab " + prefabPath);
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                go.transform.position = pos;
                var enemy = go.GetComponent<EnemyController>();
                if (enemy != null) list.Add(enemy);
            }

            BuilderUtils.SetRefArray(encounter, "enemies", list.ToArray());
            BuilderUtils.SetRefArray(encounter, "gates", gates.ToArray());
            var so = new SerializedObject(encounter);
            so.FindProperty("cameraMinX").floatValue = camMin;
            so.FindProperty("cameraMaxX").floatValue = camMax;
            so.ApplyModifiedPropertiesWithoutUndo();
            return encounter;
        }
    }
}
