using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage1.unity, the neon streets (greybox; music section3; no boss intro yet). 160 m, left to right
    /// (developer layout request 2026-12-02: bigger, platforms to climb, enemies patrolling, camera pulled back):
    ///   street (Ze drops in; fight 1: two of Stan's grunts) → fire escapes up onto rooftop A (fight 2: Leela's + Mike's
    ///   grunts) → running jump over a 4.5 m gap to rooftop B (ledges in the gap to climb back out) → up onto the higher
    ///   rooftop C → drop down into the plaza (fight 3: three grunts) → Boss George's arena → exit to Stage 2.
    /// Jump reach (MovementTuning): 3.2 m up, ~3 m across walking, ~5.9 m running, so every step up is ≤ 2.2 m.
    /// Enemies stand in the level and patrol; each fight's gates close when the player walks into it.
    /// Created ONCE: "NRB/Build Stage 1 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage1SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage1.unity";
        private const string MusicPath = "Assets/_Project/Audio/Music/section3.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/section3_BeatMap.asset";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string BossGeorge = "Assets/_Project/Prefabs/Boss_George.prefab";

        private const float MinX = -4f;
        private const float MaxX = 156f;
        private const float FloorDepth = 6f;
        private const float GateHeight = 9f;
        /// <summary>Camera distance from the play plane (the tutorial's 18 was too tight for a stage).</summary>
        private const float CameraDistance = 24f;
        private const float CameraPitch = 3f;

        private static readonly float[] WallHeights = { 2.2f, 3.0f, 1.6f, 2.6f, 3.2f, 1.8f, 2.8f, 2.2f };

        private static int ground, oneWay;
        private static Material platformMat, windowCyan, windowMagenta, cyanStrip;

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

            var streetMat = BuilderUtils.GetOrCreateMaterial("M_Street_Floor", BuilderUtils.Hex("#17162A"), Color.black);
            var curbMat = BuilderUtils.GetOrCreateMaterial("M_Street_Curb", BuilderUtils.Hex("#26243C"), Color.black);
            var buildingMat = BuilderUtils.GetOrCreateMaterial("M_Street_Building", BuilderUtils.Hex("#120F28"), Color.black);
            var buildingMat2 = BuilderUtils.GetOrCreateMaterial("M_Street_Building2", BuilderUtils.Hex("#1A1434"), Color.black);
            platformMat = BuilderUtils.GetOrCreateMaterial("M_Street_Platform", BuilderUtils.Hex("#2A2D3A"), BuilderUtils.Hex("#8A5CFF") * 0.25f);
            cyanStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripCyan", Color.black, BuilderUtils.Hex("#00F0FF") * 3f);
            var magentaStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripMagenta", Color.black, BuilderUtils.Hex("#FF2BD6") * 3f);
            var violetStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripViolet", Color.black, BuilderUtils.Hex("#8A5CFF") * 3f);
            windowCyan = BuilderUtils.GetOrCreateMaterial("M_Street_WindowCyan", BuilderUtils.Hex("#0B2A30"), BuilderUtils.Hex("#00F0FF") * 0.9f);
            windowMagenta = BuilderUtils.GetOrCreateMaterial("M_Street_WindowMagenta", BuilderUtils.Hex("#2A0B26"), BuilderUtils.Hex("#FF2BD6") * 0.7f);
            var gateMat = BuilderUtils.GetOrCreateMaterial("M_Street_Gate", BuilderUtils.Hex("#3A0B33"), BuilderUtils.Hex("#FF2BD6") * 2f);

            var level = new GameObject("Level").transform;

            // ---- Street (full length, also under the buildings) ----
            var structure = Group("Structure", level);
            float length = MaxX - MinX, midX = (MinX + MaxX) / 2f;
            // 4 m deep so its front face fills the bottom of the screen (no void under the street).
            SandboxSceneBuilder.Block("Street", structure, new Vector3(midX, -2f, 0f), new Vector3(length, 4f, FloorDepth), streetMat, ground);
            SandboxSceneBuilder.Block("Wall_Left", structure, new Vector3(MinX - 0.5f, 8f, 0f), new Vector3(1f, 18f, FloorDepth), buildingMat, ground);
            SandboxSceneBuilder.Block("Wall_Right", structure, new Vector3(MaxX + 0.5f, 8f, 0f), new Vector3(1f, 18f, FloorDepth), buildingMat, ground);
            SandboxSceneBuilder.Decor("Curb_Front", structure, new Vector3(midX, 0.05f, -FloorDepth / 2f + 0.15f), new Vector3(length, 0.1f, 0.3f), curbMat);
            SandboxSceneBuilder.Decor("Strip_Curb", structure, new Vector3(midX, 0.11f, -FloorDepth / 2f + 0.02f), new Vector3(length, 0.03f, 0.05f), cyanStrip);

            // ---- Buildings you climb (solid, Ground layer) ----
            var buildings = Group("Buildings", structure);
            Building("Building_A", buildings, 44f, 74f, 6f, buildingMat2);
            Building("Building_B", buildings, 78.5f, 100f, 6f, buildingMat);
            Building("Building_C", buildings, 100f, 112f, 9f, buildingMat2);

            // ---- Platforms (one-way) ----
            var platforms = Group("Platforms", structure);
            // Street: a couple of fire escapes to fight around.
            Platform("FireEscape_Street_1", platforms, 15f, 19f, 2.6f);
            Platform("FireEscape_Street_2", platforms, 25f, 29f, 2.6f);
            // Climb up to rooftop A (roof 6): 2.2 → 4.2 → roof.
            Platform("Climb_A_1", platforms, 35f, 39f, 2.2f);
            Platform("Climb_A_2", platforms, 40f, 43.5f, 4.2f);
            // The gap between A and B: ledges to climb back out after a missed jump.
            Platform("Gap_Ledge_1", platforms, 74.6f, 76.2f, 2.2f);
            Platform("Gap_Ledge_2", platforms, 76.8f, 78.4f, 4.2f);
            // Rooftop B up onto C (roof 9).
            Platform("Climb_C_1", platforms, 95f, 98.5f, 7.6f);
            // Plaza.
            Platform("Plaza_1", platforms, 118f, 122f, 2.6f);
            Platform("Plaza_2", platforms, 125f, 128.5f, 4.4f);

            // ---- Backdrop: a low street wall with neon trim, the skyline far behind ----
            var backdrop = Group("Backdrop", level);
            Material[] strips = { cyanStrip, magentaStrip, violetStrip };
            float x = MinX - 1f;
            for (int i = 0; x < MaxX + 1f; i++)
            {
                float w = 6f + (i * 7 % 5);
                float h = WallHeights[i % WallHeights.Length];
                float cx = x + w / 2f;
                float z = FloorDepth / 2f + 0.5f + (i % 3) * 0.6f;
                SandboxSceneBuilder.Decor("Wall_" + (i + 1), backdrop, new Vector3(cx, h / 2f - 0.5f, z), new Vector3(w, h, 1f), i % 2 == 0 ? buildingMat : buildingMat2);
                SandboxSceneBuilder.Decor("Trim_" + (i + 1), backdrop, new Vector3(cx, h - 0.6f, z - 0.52f), new Vector3(w - 0.4f, 0.08f, 0.05f), strips[i % strips.Length]);
                x += w;
            }
            var skyline = SkylineBuilder.Build(new Vector3(76f, 12f, 100f), new Vector2(250f, 32f));
            skyline.transform.SetParent(backdrop, true);

            // ---- Props (Cyberpunk Game Kit, x1.6) ----
            var props = Group("Props", level);
            var lamps = Group("StreetLamps", props);
            float[] lampX = { 2f, 14f, 26f, 38f, 116f, 128f, 140f, 152f };
            for (int i = 0; i < lampX.Length; i++)
                StreetLamp(lamps, lampX[i], i % 2 == 0 ? BuilderUtils.Hex("#9FF4FF") : BuilderUtils.Hex("#FF8AE6"));
            var signs = Group("Signs", props);
            TutorialSceneBuilder.Prop("Sign_1", signs, new Vector3(4f, 4.2f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_3", signs, new Vector3(22f, 4.6f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_2", signs, new Vector3(60f, 9.5f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_4", signs, new Vector3(106f, 12.5f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_1", signs, new Vector3(146f, 4.4f, FloorDepth / 2f - 0.1f), 180f);
            var clutter = Group("Clutter", props);
            TutorialSceneBuilder.Prop("Lootbox", clutter, new Vector3(8f, 0f, 2f), 160f);
            TutorialSceneBuilder.Prop("AC_Stacked", clutter, new Vector3(52f, 6f, 2.3f), 180f);
            TutorialSceneBuilder.Prop("Antenna_1", clutter, new Vector3(70f, 6f, 2.2f), 180f);
            TutorialSceneBuilder.Prop("AC", clutter, new Vector3(88f, 6f, 2.3f), 180f);
            TutorialSceneBuilder.Prop("Antenna_2", clutter, new Vector3(108f, 9f, 2.2f), 180f);
            TutorialSceneBuilder.Prop("Tank", clutter, new Vector3(133f, 0.7f, 2.2f), 0f);
            TutorialSceneBuilder.Prop("Fence", clutter, new Vector3(154f, 0f, 2.4f), 180f);

            // ---- Fights (enemies patrol; gates close when the player walks in) ----
            var fights = Group("Fights", level);
            var e1 = BuildEncounter("Fight1_Street", fights, gateMat, 0f, new[] { 8f, 34f }, 8f, 34f, 12f, 30f,
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(20f, 0f, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(29f, 0f, 0f)));
            var e2 = BuildEncounter("Fight2_RooftopA", fights, gateMat, 6f, new[] { 46f, 74f }, 46f, 74f, 50f, 70f,
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(58f, 6f, 0f)),
                (Grunts + "Mike's Grunt 1.prefab", new Vector3(66f, 6f, 0f)));
            var e3 = BuildEncounter("Fight3_Plaza", fights, gateMat, 0f, new[] { 134f }, 112f, 134f, 115f, 131f,
                (Grunts + "George's Grunt 1.prefab", new Vector3(119f, 0f, 0f)),
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(125f, 0f, 0f)),
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(130f, 0f, 0f)));
            var e4 = BuildEncounter("Fight4_BossGeorge", fights, gateMat, 0f, new[] { 136f }, 136f, MaxX, 140f, 152f,
                (BossGeorge, new Vector3(150f, 0f, 0f)));

            // ---- Exit (opens after the boss) ----
            var exitGo = new GameObject("ExitToStage2");
            exitGo.transform.SetParent(level);
            exitGo.transform.position = new Vector3(MaxX - 1.5f, 1.5f, 0f);
            var exitBox = exitGo.AddComponent<BoxCollider>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector3(2f, 3f, FloorDepth);
            var stageExit = exitGo.AddComponent<StageExit>();
            var exitSo = new SerializedObject(stageExit);
            exitSo.FindProperty("nextScene").stringValue = "Stage2";
            exitSo.ApplyModifiedPropertiesWithoutUndo();
            SandboxSceneBuilder.Decor("ExitGlow", exitGo.transform, new Vector3(MaxX - 0.15f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 2f), cyanStrip);

            // ---- Systems ----
            var camera = SandboxSceneBuilder.BuildCamera();
            var follow = camera.GetComponent<CameraFollow>();
            var camSo = new SerializedObject(follow);
            camSo.FindProperty("offset").vector3Value = new Vector3(0f, 3f, -CameraDistance);
            camSo.FindProperty("arenaMinX").floatValue = MinX;
            camSo.FindProperty("arenaMaxX").floatValue = MaxX;
            camSo.FindProperty("minY").floatValue = 3.6f;
            camSo.FindProperty("maxY").floatValue = 13f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            // Flatter than the tutorial's 8 degrees: less street front, more city above.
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
            spawn.transform.position = new Vector3(1f, 9f, 0f);
            SandboxSceneBuilder.BuildPlayer(spawn.transform.position, camera);
            SandboxSceneBuilder.BuildServices();
            SandboxSceneBuilder.BuildHUD();
            FxBuilder.AddSceneFx();
            MenuBuilder.AddPauseMenuToOpenScene();

            var promptPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoryBuilder.PromptPrefabPath);
            TutorialPrompt prompt = null;
            if (promptPrefab != null) prompt = ((GameObject)PrefabUtility.InstantiatePrefab(promptPrefab)).GetComponent<TutorialPrompt>();

            var director = new GameObject("StageDirector").AddComponent<StageDirector>();
            BuilderUtils.SetRef(director, "player", Object.FindAnyObjectByType<PlayerController>());
            BuilderUtils.SetRef(director, "prompt", prompt);
            BuilderUtils.SetRefArray(director, "encounters", new Object[] { e1, e2, e3, e4 });
            BuilderUtils.SetRef(director, "exit", exitGo);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BuilderUtils.Hex("#2A2650");

            BuilderUtils.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SandboxSceneBuilder.AddToBuildSettings(ScenePath);
            Debug.Log("[NRB] Built " + ScenePath);
        }

        // ---------- Helpers ----------

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>A solid building from the street up to <paramref name="roofY"/>, neon roof edge, rows of lit windows.</summary>
        private static void Building(string name, Transform parent, float x0, float x1, float roofY, Material mat)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2f;
            // Decoration goes in a sibling group: as children of the scaled block they'd be scaled with it.
            var root = Group(name, parent);
            SandboxSceneBuilder.Block("Body", root, new Vector3(cx, roofY / 2f, 0f), new Vector3(w, roofY, FloorDepth), mat, ground);
            var facade = Group("Facade", root);
            float front = -FloorDepth / 2f - 0.03f;
            SandboxSceneBuilder.Decor("RoofEdge", facade, new Vector3(cx, roofY - 0.05f, front), new Vector3(w, 0.08f, 0.05f), cyanStrip);
            int index = 0;
            for (float wy = 1.6f; wy < roofY - 1f; wy += 2.4f)
                for (float wx = x0 + 1.5f; wx < x1 - 1f; wx += 3f, index++)
                {
                    if ((index * 7 + (int)wy) % 5 == 0) continue; // a few dark windows
                    SandboxSceneBuilder.Decor("Window", facade, new Vector3(wx, wy, front),
                        new Vector3(1.1f, 0.7f, 0.04f), index % 3 == 0 ? windowMagenta : windowCyan);
                }
        }

        private static void Platform(string name, Transform parent, float x0, float x1, float topY)
        {
            SandboxSceneBuilder.Block(name, parent, new Vector3((x0 + x1) / 2f, topY - 0.125f, 0.5f), new Vector3(x1 - x0, 0.25f, 2.5f), platformMat, oneWay);
        }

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

        private static void StreetLamp(Transform parent, float x, Color color)
        {
            var lamp = TutorialSceneBuilder.Prop("Light_Street_1", parent, new Vector3(x, 0f, 2.2f), 180f);
            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(lamp != null ? lamp.transform : parent, true);
            lightGo.transform.position = new Vector3(x, 4.6f, 1.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 10f;
            light.intensity = 5f;
            light.shadows = LightShadows.None;
        }
    }
}
