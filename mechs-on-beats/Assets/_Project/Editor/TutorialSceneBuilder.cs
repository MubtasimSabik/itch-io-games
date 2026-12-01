using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Tutorial.unity, the player's house (developer layout 2026-12-02): a closed workshop, 32 m wide.
    /// Door + friend bots at their computers on the left, a punching bag hanging from a beam in the middle, Leela
    /// standing dormant on the right, and a floor section + exit section that vanish when the room collapses (chasm
    /// with respawn, then a drop into Stage 1). Cyberpunk-kit props are placed at x1.6 (the kit is modelled small)
    /// under "Props" groups for the developer to rearrange.
    /// The scene is created ONCE: "NRB/Build Tutorial Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class TutorialSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Tutorial.unity";
        private const string MusicPath = "Assets/_Project/Audio/Music/neon_pump_130bpm_loop.wav";
        private const string Kit = "Assets/_Project/Art/Props/Kit/";
        public const float PropScale = 1.6f;

        private const float HalfWidth = 16f;
        private const float RoomHeight = 7.5f;
        private const float FloorDepth = 6f;

        [MenuItem("NRB/Build Tutorial Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Tutorial scene already exists; not overwriting your layout. Use 'Build Tutorial Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Tutorial Scene (overwrite)")]
        public static void Build()
        {
            EditorSceneManager.SaveOpenScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int ground = LayerMask.NameToLayer("Ground");

            var floorMat = BuilderUtils.GetOrCreateMaterial("M_House_Floor", BuilderUtils.Hex("#1B1A2E"), Color.black);
            var wallMat = BuilderUtils.GetOrCreateMaterial("M_House_Wall", BuilderUtils.Hex("#14132A"), Color.black);
            var metalMat = BuilderUtils.GetOrCreateMaterial("M_House_Metal", BuilderUtils.Hex("#3A3D48"), Color.black);
            var voidMat = BuilderUtils.GetOrCreateMaterial("M_House_Void", BuilderUtils.Hex("#05040C"), Color.black);

            var level = new GameObject("Level").transform;
            var room = level.gameObject.AddComponent<TutorialRoom>();

            // ---- Structure (colliders on Ground) ----
            var structure = Group("Structure", level);
            SandboxSceneBuilder.Block("Floor_Main", structure, new Vector3(-5f, -0.5f, 0f), new Vector3(22f, 1f, FloorDepth), floorMat, ground);
            var floorCollapse = SandboxSceneBuilder.Block("Floor_Collapse", structure, new Vector3(7.75f, -0.5f, 0f), new Vector3(3.5f, 1f, FloorDepth), floorMat, ground);
            SandboxSceneBuilder.Block("Floor_Ledge", structure, new Vector3(11.25f, -0.5f, 0f), new Vector3(3.5f, 1f, FloorDepth), floorMat, ground);
            var floorExit = SandboxSceneBuilder.Block("Floor_Exit", structure, new Vector3(14.5f, -0.5f, 0f), new Vector3(3f, 1f, FloorDepth), floorMat, ground);
            SandboxSceneBuilder.Block("Wall_Left", structure, new Vector3(-HalfWidth - 0.5f, RoomHeight / 2f, 0f), new Vector3(1f, RoomHeight + 2f, FloorDepth), wallMat, ground);
            SandboxSceneBuilder.Block("Wall_Right", structure, new Vector3(HalfWidth + 0.5f, RoomHeight / 2f, 0f), new Vector3(1f, RoomHeight + 2f, FloorDepth), wallMat, ground);
            SandboxSceneBuilder.Block("Ceiling", structure, new Vector3(0f, RoomHeight + 0.5f, 0f), new Vector3(HalfWidth * 2f + 2f, 1f, FloorDepth), wallMat, ground);
            SandboxSceneBuilder.Decor("BackWall", structure, new Vector3(0f, RoomHeight / 2f, FloorDepth / 2f + 0.25f), new Vector3(HalfWidth * 2f + 2f, RoomHeight + 2f, 0.5f), wallMat);
            // Below the breakable floor: a dark void you can see once it's gone.
            var voidBox = SandboxSceneBuilder.Decor("Void", structure, new Vector3(11f, -6f, 0f), new Vector3(12f, 1f, FloorDepth), voidMat);

            // ---- After the collapse: chasm respawn + exit drop ----
            var after = Group("AfterCollapse", level);
            var respawnPoint = new GameObject("ChasmRespawnPoint").transform;
            respawnPoint.SetParent(after);
            respawnPoint.position = new Vector3(5.2f, 0.3f, 0f);
            var pit = Trigger("ChasmFall", after, new Vector3(7.75f, -3f, 0f), new Vector3(3.5f, 2f, FloorDepth));
            var fall = pit.AddComponent<FallRespawn>();
            BuilderUtils.SetRef(fall, "respawnPoint", respawnPoint);
            var exit = Trigger("ExitToStage1", after, new Vector3(14.5f, -3f, 0f), new Vector3(3f, 2f, FloorDepth));
            exit.AddComponent<StageExit>();
            voidBox.transform.SetParent(after, true);

            BuilderUtils.SetRefArray(room, "collapsePieces", new Object[] { floorCollapse, floorExit });
            BuilderUtils.SetRefArray(room, "afterCollapse", new Object[] { after.gameObject });

            // ---- Props (Cyberpunk Game Kit, x1.6) ----
            var props = Group("Props", level);
            var entrance = Group("Entrance", props);
            Prop("Door", entrance, new Vector3(-14.8f, 0f, 2.9f), 180f);
            Prop("Sign_Small_1", entrance, new Vector3(-13.6f, 2.4f, 2.95f), 180f);
            Prop("Lootbox", entrance, new Vector3(-12.8f, 0f, 1.6f), 160f);

            var workshop = Group("FriendsWorkshop", props);
            Prop("Computer", workshop, new Vector3(-11.4f, 0f, 2.4f), 180f);
            Prop("Computer_Large", workshop, new Vector3(-8.8f, 0f, 2.5f), 180f);
            Prop("TV_1", workshop, new Vector3(-10.2f, 3.4f, 2.95f), 180f);
            Prop("TV_2", workshop, new Vector3(-7.2f, 3.8f, 2.95f), 180f);
            Prop("Tank", workshop, new Vector3(-6.4f, 0.7f, 2.2f), 0f);

            var training = Group("TrainingArea", props);
            SandboxSceneBuilder.Decor("BagBeam", training, new Vector3(-2f, 6.75f, 0f), new Vector3(3.2f, 0.25f, 0.35f), metalMat);
            Prop("Support_Long", training, new Vector3(-4.4f, 2.85f, 2.9f), 180f);
            Prop("Support_Long", training, new Vector3(1.4f, 2.85f, 2.9f), 180f);
            Prop("Sign_2", training, new Vector3(-0.5f, 4.6f, 2.95f), 180f);

            var ceiling = Group("Ceiling", props);
            Prop("Pipe_2", ceiling, new Vector3(-9f, 7.05f, 2.4f), 0f);
            Prop("Pipe_2", ceiling, new Vector3(4f, 7.05f, 2.4f), 0f);
            Prop("Cable_Long", ceiling, new Vector3(-5.5f, 7.5f, 2.2f), 0f);
            Prop("Cable_Thick", ceiling, new Vector3(8.5f, 7.5f, 2.1f), 0f);
            Prop("AC_Side", ceiling, new Vector3(12.5f, 5.2f, 2.6f), 180f);

            var lights = Group("Lights", props);
            HangingLight(lights, new Vector3(-10f, 7.0f, 1f), BuilderUtils.Hex("#FFE3B8"));
            HangingLight(lights, new Vector3(-2f, 7.0f, 1f), BuilderUtils.Hex("#FFE3B8"));
            HangingLight(lights, new Vector3(6f, 7.0f, 1f), BuilderUtils.Hex("#9FF4FF"));

            // ---- Characters ----
            var cast = Group("Cast", level);
            FriendBot(cast, "FriendBot_Legs", new Vector3(-11.6f, 0f, 1f), 1);
            FriendBot(cast, "FriendBot_Arms", new Vector3(-9.6f, 0f, 1f), -1);
            BuildPunchingBag(cast, new Vector3(-2f, 0f, 0f), metalMat);
            var leelaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Boss_Leela.prefab");
            if (leelaPrefab != null)
            {
                var leela = (GameObject)PrefabUtility.InstantiatePrefab(leelaPrefab, cast);
                leela.name = "Leela_Dummy";
                leela.transform.position = new Vector3(4f, 0f, 0f);
                var dormant = leela.AddComponent<DormantEnemy>();
                BuilderUtils.SetRef(dormant, "visual", leela.transform.Find("Visual"));
            }

            // ---- Systems ----
            var camera = SandboxSceneBuilder.BuildCamera();
            var follow = camera.GetComponent<CameraFollow>();
            var so = new SerializedObject(follow);
            so.FindProperty("arenaMinX").floatValue = -HalfWidth;
            so.FindProperty("arenaMaxX").floatValue = HalfWidth;
            so.FindProperty("minY").floatValue = 3.6f;
            so.FindProperty("maxY").floatValue = 4.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.position = new Vector3(-12f, 3.8f, -18f);

            var sun = new GameObject("Directional Light");
            sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = BuilderUtils.Hex("#B8B4FF");
            sunLight.intensity = 0.35f;
            sunLight.shadows = LightShadows.Soft;

            SandboxSceneBuilder.BuildBeatClock(MusicPath);
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(-13.5f, 0.3f, 0f);
            SandboxSceneBuilder.BuildPlayer(spawn.transform.position, camera);
            SandboxSceneBuilder.BuildServices();
            SandboxSceneBuilder.BuildHUD();
            FxBuilder.AddSceneFx();
            MenuBuilder.AddPauseMenuToOpenScene();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BuilderUtils.Hex("#2E2A48");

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

        /// <summary>A kit prop at x1.6, rotated about Y (180 turns the kit's front toward the camera).</summary>
        public static GameObject Prop(string kitName, Transform parent, Vector3 position, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + kitName + ".fbx");
            if (asset == null)
            {
                Debug.LogWarning("[NRB] Missing kit prop " + kitName);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
            go.transform.localScale *= PropScale;
            go.isStatic = true;
            return go;
        }

        private static GameObject Trigger(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            return go;
        }

        private static void HangingLight(Transform parent, Vector3 pos, Color color)
        {
            var lamp = Prop("Light_Square", parent, pos, 0f);
            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(lamp != null ? lamp.transform : parent, true);
            lightGo.transform.position = pos + Vector3.down * 0.8f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 11f;
            light.intensity = 6f;
            light.shadows = LightShadows.None;
        }

        private static void FriendBot(Transform parent, string name, Vector3 pos, int facing)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Friends/" + name + ".prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            var bot = go.GetComponent<FriendBot>();
            var so = new SerializedObject(bot);
            so.FindProperty("facing").intValue = facing;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Hanging bag from primitives: chain links, a padded body with two glowing bands and a steel cap. The body
        /// carries the trigger hurtbox (Enemy layer, so the player's hitbox finds it), PunchingBag and HitFlash.
        /// </summary>
        private static void BuildPunchingBag(Transform parent, Vector3 floorPos, Material metal)
        {
            var leather = BuilderUtils.GetOrCreateMaterial("M_Bag_Leather", BuilderUtils.Hex("#5A1F24"), Color.black);
            var band = BuilderUtils.GetOrCreateMaterial("M_Bag_Band", BuilderUtils.Hex("#0B2A30"), BuilderUtils.Hex("#00F0FF") * 2f);

            var root = new GameObject("PunchingBag").transform;
            root.SetParent(parent);
            root.position = floorPos;
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0f, 6.6f, 0f);

            // Chain: short links down to the bag's top (body top sits at y = 2.4 above the floor).
            const float bodyTop = 2.4f;
            float chainLength = 6.6f - bodyTop;
            int links = 8;
            for (int i = 0; i < links; i++)
            {
                var link = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                link.name = "Link_" + i;
                Object.DestroyImmediate(link.GetComponent<Collider>());
                link.transform.SetParent(pivot, false);
                link.transform.localPosition = new Vector3(0f, -(i + 0.5f) * chainLength / links, 0f);
                link.transform.localScale = new Vector3(0.07f, chainLength / links * 0.45f, 0.07f);
                link.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f);
                link.GetComponent<Renderer>().sharedMaterial = metal;
            }

            var body = new GameObject("Bag");
            body.layer = LayerMask.NameToLayer("Enemy");
            body.transform.SetParent(pivot, false);
            body.transform.localPosition = new Vector3(0f, -(6.6f - 1.5f), 0f); // centre at y = 1.5
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.radius = 0.5f;
            capsule.height = 1.8f;

            Part(PrimitiveType.Capsule, "Body", body.transform, Vector3.zero, new Vector3(0.95f, 0.9f, 0.95f), leather);
            Part(PrimitiveType.Cylinder, "Band_Top", body.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.99f, 0.04f, 0.99f), band);
            Part(PrimitiveType.Cylinder, "Band_Bottom", body.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.99f, 0.04f, 0.99f), band);
            Part(PrimitiveType.Cylinder, "Cap", body.transform, new Vector3(0f, 0.88f, 0f), new Vector3(0.55f, 0.06f, 0.55f), metal);

            body.AddComponent<Hurtbox>();
            var bag = body.AddComponent<PunchingBag>();
            BuilderUtils.SetRef(bag, "pivot", pivot);
            var flash = body.AddComponent<HitFlash>();
            BuilderUtils.SetRef(flash, "feel", AssetDatabase.LoadAssetAtPath<FeelTuning>(CombatDataBuilder.FeelPath));
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
