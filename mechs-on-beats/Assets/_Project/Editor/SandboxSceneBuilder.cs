using NeonRhythmBrawl.Core;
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
        private const string MaterialFolder = "Assets/_Project/Art/Materials";
        private const string MusicPath = "Assets/_Project/Audio/Music/neon_pump_130bpm_loop.wav";

        // Palette from AGENTS.md.
        private static readonly Color Background = Hex("#0B0A1F");
        private static readonly Color Cyan = Hex("#00F0FF");
        private static readonly Color Accent = Hex("#8A5CFF");
        private static readonly Color Magenta = Hex("#FF2BD6");

        private const float ArenaHalfWidth = 20f;
        private const float ArenaHeight = 20f;
        private const float FloorDepth = 6f;

        [MenuItem("NRB/Build Sandbox Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorMat = GetOrCreateMaterial("M_Sandbox_Floor", Hex("#15132E"), Color.black);
            var wallMat = GetOrCreateMaterial("M_Sandbox_Wall", Hex("#100E26"), Color.black);
            var platformMat = GetOrCreateMaterial("M_Sandbox_Platform", Hex("#1A1640"), Accent * 0.35f);
            var stripCyanMat = GetOrCreateMaterial("M_Sandbox_StripCyan", Color.black, Cyan * 3f);
            var stripMagentaMat = GetOrCreateMaterial("M_Sandbox_StripMagenta", Color.black, Magenta * 3f);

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

            BuildCamera();
            BuildLight();
            BuildBeatClock();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#2A2650");

            EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[NRB] Built " + ScenePath);
        }

        private static void BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            // Side-on with a slight downward tilt so platform tops read clearly.
            go.transform.SetPositionAndRotation(new Vector3(0f, 5f, -20f), Quaternion.Euler(8f, 0f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            go.AddComponent<AudioListener>();

            // URP needs its per-camera data component to pick up post-processing later.
            var urpData = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpData != null) go.AddComponent(urpData);
        }

        private static void BuildBeatClock()
        {
            var go = new GameObject("BeatClock");
            var source = go.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (source.clip == null) Debug.LogError("[NRB] Music clip not found at " + MusicPath);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;

            var clock = go.AddComponent<BeatClock>();
            var starter = go.AddComponent<SongStarter>();
            var hud = go.AddComponent<BeatDebugHUD>();
            go.AddComponent<VolumeControl>();
            SetRef(starter, "beatClock", clock);
            SetRef(hud, "beatClock", clock);
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLight()
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Hex("#B8B4FF");
            light.intensity = 0.8f;
            light.shadows = LightShadows.Soft;
        }

        private static GameObject Block(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, int layer)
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

        private static void Decor(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = Block(name, parent, pos, size, mat, 0);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Placeholder URP/Lit materials until the NeonLit shader lands on Day 4.
        private static Material GetOrCreateMaterial(string name, Color baseColor, Color emission)
        {
            EnsureFolder(MaterialFolder);
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", 0.2f);
            bool emissive = emission.maxColorComponent > 0f;
            mat.SetColor("_EmissionColor", emission);
            if (emissive) mat.EnableKeyword("_EMISSION");
            else mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AddToBuildSettings(string path)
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
