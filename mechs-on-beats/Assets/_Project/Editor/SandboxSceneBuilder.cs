using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Regenerates the Sandbox test room from code so it can be rebuilt after any layout change
    /// instead of hand-editing scene YAML. Overwrites Scenes/Sandbox.unity.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox.unity";
        private const string MusicPath = "Assets/_Project/Audio/Music/neon_pump_130bpm_loop.wav";

        // Palette from AGENTS.md.
        private static readonly Color Background = BuilderUtils.Hex("#0B0A1F");
        private static readonly Color Cyan = BuilderUtils.Hex("#00F0FF");
        private static readonly Color Accent = BuilderUtils.Hex("#8A5CFF");
        private static readonly Color Magenta = BuilderUtils.Hex("#FF2BD6");

        private const float ArenaHalfWidth = 20f;
        private const float ArenaHeight = 20f;
        private const float FloorDepth = 6f;

        [MenuItem("NRB/Build Sandbox Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorMat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_Floor", BuilderUtils.Hex("#15132E"), Color.black);
            var wallMat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_Wall", BuilderUtils.Hex("#100E26"), Color.black);
            var platformMat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_Platform", BuilderUtils.Hex("#1A1640"), Accent * 0.35f);
            var stripCyanMat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_StripCyan", Color.black, Cyan * 3f);
            var stripMagentaMat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_StripMagenta", Color.black, Magenta * 3f);

            int ground = LayerMask.NameToLayer("Ground");
            int oneWay = LayerMask.NameToLayer("OneWay");
            if (ground < 0 || oneWay < 0)
            {
                Debug.LogError("[NRB] Sandbox needs the 'Ground' and 'OneWay' layers (Project Settings > Tags and Layers).");
                return;
            }

            var level = new GameObject("Level").transform;

            // Solid geometry: floor and side walls block the player; one-way platforms are on their own layer
            // so the movement code can let the player pass up through them.
            Block("Floor", level, new Vector3(0f, -0.5f, 0f), new Vector3(ArenaHalfWidth * 2f, 1f, FloorDepth), floorMat, ground);
            Block("Wall_Left", level, new Vector3(-ArenaHalfWidth - 0.5f, ArenaHeight / 2f, 0f), new Vector3(1f, ArenaHeight, FloorDepth), wallMat, ground);
            Block("Wall_Right", level, new Vector3(ArenaHalfWidth + 0.5f, ArenaHeight / 2f, 0f), new Vector3(1f, ArenaHeight, FloorDepth), wallMat, ground);

            var platforms = new GameObject("Platforms").transform;
            platforms.SetParent(level);
            Block("Platform_LeftLow", platforms, new Vector3(-9f, 2.5f, 0f), new Vector3(5f, 0.3f, 3f), platformMat, oneWay);
            Block("Platform_Mid", platforms, new Vector3(0f, 4.5f, 0f), new Vector3(5f, 0.3f, 3f), platformMat, oneWay);
            Block("Platform_RightLow", platforms, new Vector3(9f, 2.5f, 0f), new Vector3(5f, 0.3f, 3f), platformMat, oneWay);
            Block("Platform_High", platforms, new Vector3(-4f, 7.5f, 0f), new Vector3(4f, 0.3f, 3f), platformMat, oneWay);

            // Back wall and neon strips are decoration only: no colliders.
            var deco = new GameObject("Decoration").transform;
            deco.SetParent(level);
            Decor("BackWall", deco, new Vector3(0f, ArenaHeight / 2f - 1f, FloorDepth / 2f + 0.25f), new Vector3(ArenaHalfWidth * 2f + 2f, ArenaHeight + 2f, 0.5f), wallMat);
            Decor("Strip_FloorEdge", deco, new Vector3(0f, 0.01f, -FloorDepth / 2f), new Vector3(ArenaHalfWidth * 2f, 0.04f, 0.08f), stripCyanMat);
            Decor("Strip_BackLow", deco, new Vector3(0f, 1.2f, FloorDepth / 2f), new Vector3(ArenaHalfWidth * 2f, 0.08f, 0.05f), stripMagentaMat);
            Decor("Strip_BackHigh", deco, new Vector3(0f, 10f, FloorDepth / 2f), new Vector3(ArenaHalfWidth * 2f, 0.08f, 0.05f), stripCyanMat);

            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 1f, 0f);

            var camera = BuildCamera();
            BuildLight();
            BuildBeatClock(MusicPath);
            BuildPlayer(spawn.transform.position, camera);
            BuildServices();
            // One punching bag up on a platform for tuning air attacks; grunts own the floor.
            BuildDummy("Dummy_Platform", new Vector3(9f, 2.65f, 0f));
            BuildGrunts();
            BuildHUD();
            FxBuilder.AddSceneFx();
            MenuBuilder.AddPauseMenuToOpenScene();
            SandboxEnemySwap.AddSwapButtons();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BuilderUtils.Hex("#2A2650");

            BuilderUtils.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[NRB] Built " + ScenePath);
        }

        internal static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            // Side-on with a slight downward tilt so platform tops read clearly.
            go.transform.SetPositionAndRotation(new Vector3(0f, 4f, -18f), Quaternion.Euler(8f, 0f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            go.AddComponent<AudioListener>();

            // URP needs its per-camera data component to pick up post-processing later.
            var urpData = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpData != null) go.AddComponent(urpData);
            var follow = go.AddComponent<CameraFollow>();
            var followSo = new SerializedObject(follow);
            followSo.FindProperty("offset").vector3Value = new Vector3(0f, 3f, -18f);
            followSo.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<ScreenShake>();
            return cam;
        }

        internal static void BuildPlayer(Vector3 position, Camera camera)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabBuilder.PrefabPath);
            if (prefab == null) prefab = PlayerPrefabBuilder.Build();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.position = position;
            BuilderUtils.SetRef(camera.GetComponent<CameraFollow>(), "target", player.transform);
        }

        /// <summary>Global services: hit-stop (sole owner of timeScale) and the hit feedback listener.</summary>
        internal static void BuildServices()
        {
            var go = new GameObject("Services");
            var hitStop = go.AddComponent<HitStop>();
            BuilderUtils.SetRef(hitStop, "feel", AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath));
            var feedback = go.AddComponent<HitFeedback>();
            BuilderUtils.SetRef(feedback, "feel", AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath));
            go.AddComponent<AttackTokenManager>();
        }

        internal static void BuildHUD()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HUDBuilder.PrefabPath);
            if (prefab == null) prefab = HUDBuilder.Build();
            PrefabUtility.InstantiatePrefab(prefab);
        }

        private static void BuildGrunts()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabBuilder.PrefabPath);
            if (prefab == null) prefab = EnemyPrefabBuilder.Build();

            var group = new GameObject("Enemies").transform;
            // One grunt while its moveset and guard are being tuned; add positions here for crowds.
            var positions = new[] { new Vector3(6f, 0f, 0f) };
            var enemies = new EnemyController[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                go.name = "Grunt_" + (i + 1);
                go.transform.position = positions[i];
                enemies[i] = go.GetComponent<EnemyController>();
            }

            var points = new Transform[2];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new GameObject("EnemySpawn_" + (i + 1)).transform;
                points[i].SetParent(group);
                points[i].position = new Vector3(i == 0 ? -16f : 16f, 0.2f, 0f);
            }

            var respawner = group.gameObject.AddComponent<EnemyRespawner>();
            BuilderUtils.SetRefArray(respawner, "enemies", enemies);
            BuilderUtils.SetRefArray(respawner, "spawnPoints", points);
        }

        private static void BuildDummy(string name, Vector3 position)
        {
            var mat = BuilderUtils.GetOrCreateMaterial("M_Dummy", BuilderUtils.Hex("#2A0E2A"), Magenta * 0.5f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.layer = LayerMask.NameToLayer("Enemy");
            go.transform.position = position;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());

            // Pivot at the feet like the player; mesh is a child so the root stays the physics body.
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.4f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            go.AddComponent<Rigidbody>().mass = 1f;
            go.AddComponent<Hurtbox>();
            go.AddComponent<TrainingDummy>();
            var flash = go.AddComponent<HitFlash>();
            BuilderUtils.SetRef(flash, "feel", AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath));
            go.AddComponent<FsmDebugLabel>();

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mesh.name = "Mesh";
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(go.transform, false);
            mesh.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            mesh.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            mesh.GetComponent<Renderer>().sharedMaterial = mat;
        }

        internal static BeatClock BuildBeatClock(string musicPath)
        {
            var go = new GameObject("BeatClock");
            var source = go.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
            if (source.clip == null) Debug.LogError("[NRB] Music clip not found at " + musicPath);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;

            var clock = go.AddComponent<BeatClock>();
            var starter = go.AddComponent<SongStarter>();
            var hud = go.AddComponent<BeatDebugHUD>();
            BuilderUtils.SetRef(starter, "beatClock", clock);
            BuilderUtils.SetRef(hud, "beatClock", clock);
            go.AddComponent<MusicVolume>();
            return clock;
        }

        internal static void BuildLight()
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = BuilderUtils.Hex("#B8B4FF");
            light.intensity = 0.8f;
            light.shadows = LightShadows.Soft;
        }

        internal static GameObject Block(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.isStatic = true;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject Decor(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = Block(name, parent, pos, size, mat, 0);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        internal static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == path) return;

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
            {
                new EditorBuildSettingsScene(path, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
