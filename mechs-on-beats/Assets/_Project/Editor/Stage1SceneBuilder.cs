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
    /// Builds Scenes/Stage1.unity, a greybox street (developer request 2026-12-02: greybox, music section3, no boss
    /// intro yet). 68 m long, left to right: Ze drops in from above (the tutorial's hop down), then three gated fights:
    /// one Stan's grunt, a pair (Leela's + George's grunts, one behind the player), then Boss George. The exit to Stage 2
    /// opens after the boss. Building fronts, street lamps and signs are placeholders under Level/Props to rearrange.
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
        private const float MaxX = 64f;
        private const float FloorDepth = 6f;
        private const float GateHeight = 9f;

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
            int ground = LayerMask.NameToLayer("Ground");
            int oneWay = LayerMask.NameToLayer("OneWay");

            var streetMat = BuilderUtils.GetOrCreateMaterial("M_Street_Floor", BuilderUtils.Hex("#17162A"), Color.black);
            var curbMat = BuilderUtils.GetOrCreateMaterial("M_Street_Curb", BuilderUtils.Hex("#26243C"), Color.black);
            var buildingMat = BuilderUtils.GetOrCreateMaterial("M_Street_Building", BuilderUtils.Hex("#120F28"), Color.black);
            var buildingMat2 = BuilderUtils.GetOrCreateMaterial("M_Street_Building2", BuilderUtils.Hex("#1A1434"), Color.black);
            var platformMat = BuilderUtils.GetOrCreateMaterial("M_Street_Platform", BuilderUtils.Hex("#2A2D3A"), BuilderUtils.Hex("#8A5CFF") * 0.25f);
            var cyanStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripCyan", Color.black, BuilderUtils.Hex("#00F0FF") * 3f);
            var magentaStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripMagenta", Color.black, BuilderUtils.Hex("#FF2BD6") * 3f);
            var violetStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripViolet", Color.black, BuilderUtils.Hex("#8A5CFF") * 3f);
            var gateMat = BuilderUtils.GetOrCreateMaterial("M_Street_Gate", BuilderUtils.Hex("#3A0B33"), BuilderUtils.Hex("#FF2BD6") * 2f);

            var level = new GameObject("Level").transform;

            // ---- Structure ----
            var structure = Group("Structure", level);
            float length = MaxX - MinX;
            SandboxSceneBuilder.Block("Street", structure, new Vector3((MinX + MaxX) / 2f, -0.5f, 0f), new Vector3(length, 1f, FloorDepth), streetMat, ground);
            SandboxSceneBuilder.Block("Wall_Left", structure, new Vector3(MinX - 0.5f, 6f, 0f), new Vector3(1f, 14f, FloorDepth), buildingMat, ground);
            SandboxSceneBuilder.Block("Wall_Right", structure, new Vector3(MaxX + 0.5f, 6f, 0f), new Vector3(1f, 14f, FloorDepth), buildingMat, ground);
            SandboxSceneBuilder.Decor("Curb_Front", structure, new Vector3((MinX + MaxX) / 2f, 0.05f, -FloorDepth / 2f + 0.15f), new Vector3(length, 0.1f, 0.3f), curbMat);
            SandboxSceneBuilder.Decor("Strip_Curb", structure, new Vector3((MinX + MaxX) / 2f, 0.11f, -FloorDepth / 2f + 0.02f), new Vector3(length, 0.03f, 0.05f), cyanStrip);

            var platforms = Group("Platforms", structure);
            SandboxSceneBuilder.Block("FireEscape_1", platforms, new Vector3(15f, 2.6f, 0.5f), new Vector3(4f, 0.25f, 2.5f), platformMat, oneWay);
            SandboxSceneBuilder.Block("FireEscape_2", platforms, new Vector3(32f, 2.6f, 0.5f), new Vector3(4f, 0.25f, 2.5f), platformMat, oneWay);
            SandboxSceneBuilder.Block("FireEscape_3", platforms, new Vector3(36.5f, 4.6f, 0.5f), new Vector3(3.5f, 0.25f, 2.5f), platformMat, oneWay);

            // ---- Backdrop: building fronts with neon trim ----
            var backdrop = Group("Backdrop", level);
            float[] widths = { 9f, 7f, 10f, 6f, 8f, 11f, 7f, 10f };
            // A low street wall: the camera only sees ~4.5 m up at the back, so the skyline must show over it.
            float[] heights = SkylineBuilder.WallHeights;
            Material[] strips = { cyanStrip, magentaStrip, violetStrip };
            float x = MinX - 1f;
            for (int i = 0; i < widths.Length; i++)
            {
                float w = widths[i], h = heights[i];
                var mat = i % 2 == 0 ? buildingMat : buildingMat2;
                float cx = x + w / 2f;
                float z = FloorDepth / 2f + 0.5f + (i % 3) * 0.6f;
                SandboxSceneBuilder.Decor("Building_" + (i + 1), backdrop, new Vector3(cx, h / 2f - 0.5f, z), new Vector3(w, h, 1f), mat);
                SandboxSceneBuilder.Decor("Trim_" + (i + 1), backdrop, new Vector3(cx, h - 0.6f, z - 0.52f), new Vector3(w - 0.4f, 0.08f, 0.05f), strips[i % strips.Length]);
                SandboxSceneBuilder.Decor("Awning_" + (i + 1), backdrop, new Vector3(cx, h * 0.45f, z - 0.52f), new Vector3(w * 0.6f, 0.06f, 0.05f), strips[(i + 1) % strips.Length]);
                x += w;
            }
            SkylineBuilder.Build().transform.SetParent(backdrop, false);

            // ---- Props (Cyberpunk Game Kit, x1.6) ----
            var props = Group("Props", level);
            var lamps = Group("StreetLamps", props);
            for (float lx = 2f; lx < MaxX; lx += 12f)
                StreetLamp(lamps, lx, (int)lx % 24 == 2 ? BuilderUtils.Hex("#9FF4FF") : BuilderUtils.Hex("#FF8AE6"));
            var signs = Group("Signs", props);
            TutorialSceneBuilder.Prop("Sign_1", signs, new Vector3(4f, 5.5f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_3", signs, new Vector3(20f, 6.5f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_2", signs, new Vector3(40f, 5f, FloorDepth / 2f - 0.1f), 180f);
            TutorialSceneBuilder.Prop("Sign_4", signs, new Vector3(54f, 7f, FloorDepth / 2f - 0.1f), 180f);
            var clutter = Group("Clutter", props);
            TutorialSceneBuilder.Prop("Lootbox", clutter, new Vector3(8f, 0f, 2f), 160f);
            TutorialSceneBuilder.Prop("AC_Stacked", clutter, new Vector3(27f, 0f, 2.3f), 180f);
            TutorialSceneBuilder.Prop("Tank", clutter, new Vector3(45f, 0.7f, 2.2f), 0f);
            TutorialSceneBuilder.Prop("Fence", clutter, new Vector3(60f, 0f, 2.4f), 180f);

            // ---- Fights ----
            var fights = Group("Fights", level);
            var e1 = BuildEncounter("Fight1_Grunt", fights, gateMat, ground, 6f, 22f, 9f, 19f,
                (Grunts + "Stan's Grunt 1.prefab", new Vector3(19f, 4f, 0f)));
            var e2 = BuildEncounter("Fight2_Pair", fights, gateMat, ground, 26f, 42f, 30f, 38f,
                (Grunts + "Leela's Grunt 1.prefab", new Vector3(39f, 5f, 0f)),
                (Grunts + "George's Grunt 1.prefab", new Vector3(28f, 5f, 0f)));
            var e3 = BuildEncounter("Fight3_BossGeorge", fights, gateMat, ground, 46f, MaxX, 49f, 58f,
                (BossGeorge, new Vector3(59f, 0f, 0f)));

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
            camSo.FindProperty("arenaMinX").floatValue = MinX;
            camSo.FindProperty("arenaMaxX").floatValue = MaxX;
            camSo.FindProperty("minY").floatValue = 3.6f;
            camSo.FindProperty("maxY").floatValue = 5.5f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.position = new Vector3(2f, 3.8f, -18f);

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
            BuilderUtils.SetRefArray(director, "encounters", new Object[] { e1, e2, e3 });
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

        /// <summary>
        /// One fight: gates at <paramref name="leftGate"/> / <paramref name="rightGate"/> (switched off until it starts),
        /// a trigger between <paramref name="triggerMin"/> and <paramref name="triggerMax"/> (inside the gates, so the
        /// player is never caught in a closing gate), the camera locked to the gates, and its enemies (saved switched off).
        /// </summary>
        private static Encounter BuildEncounter(string name, Transform parent, Material gateMat, int ground,
            float leftGate, float rightGate, float triggerMin, float triggerMax, params (string prefab, Vector3 pos)[] enemies)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = new Vector3((triggerMin + triggerMax) / 2f, 2f, 0f);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(triggerMax - triggerMin, 4f, FloorDepth);
            var encounter = root.AddComponent<Encounter>();

            var gates = new System.Collections.Generic.List<Object>();
            if (leftGate > MinX) gates.Add(Gate("Gate_Left", root.transform, leftGate, gateMat, ground));
            if (rightGate < MaxX) gates.Add(Gate("Gate_Right", root.transform, rightGate, gateMat, ground));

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
                go.SetActive(false);
                if (enemy != null) list.Add(enemy);
            }

            BuilderUtils.SetRefArray(encounter, "enemies", list.ToArray());
            BuilderUtils.SetRefArray(encounter, "gates", gates.ToArray());
            var so = new SerializedObject(encounter);
            so.FindProperty("cameraMinX").floatValue = Mathf.Max(MinX, leftGate);
            so.FindProperty("cameraMaxX").floatValue = Mathf.Min(MaxX, rightGate);
            so.ApplyModifiedPropertiesWithoutUndo();
            return encounter;
        }

        private static GameObject Gate(string name, Transform parent, float x, Material mat, int ground)
        {
            var gate = SandboxSceneBuilder.Block(name, parent, new Vector3(x, GateHeight / 2f, 0f), new Vector3(0.3f, GateHeight, FloorDepth), mat, ground);
            gate.isStatic = false; // switched on and off
            gate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            gate.SetActive(false);
            return gate;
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
