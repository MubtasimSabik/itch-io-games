using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Gauntlet.unity: a copy of the Sandbox arena (kept as it is; the
    /// Sandbox stays the test room) without its test pieces (dummies, debug enemy spawner, friend bots), with neon lights
    /// added, its own platforms turned into round 1's layout plus three more layouts in the same plain neon style (no kit
    /// set pieces), a StageDirector (title card, death line, restart), and the GauntletDirector running the waves from
    /// Data/Gauntlet/GauntletRun.asset (created once with the approved outline; edit the asset to rebalance).
    /// Created ONCE: "NRB/Build Gauntlet Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class GauntletSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Gauntlet.unity";
        private const string SandboxPath = "Assets/_Project/Scenes/Sandbox.unity";
        private const string RunPath = "Assets/_Project/Data/Gauntlet/GauntletRun.asset";
        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string Bosses = "Assets/_Project/Prefabs/";
        private const string Maps = "Assets/_Project/Data/Audio/BeatMaps/";
        public const string Title = "THE GAUNTLET";
        // Smaller than the Sandbox's 40 m (arena too big, camera too close).
        private const float HalfWidth = 14f;
        private const float CameraDistance = 26f;
        // The camera's lowest height: with its 8° tilt the floor's front edge sits 15% above the bottom of the screen,
        // so standing on the floor never fills the lower half with the dark under the floor.
        private const float CameraMinY = 7.75f;

        private static readonly Color Cyan = BuilderUtils.Hex("#00F0FF");
        private static readonly Color Magenta = BuilderUtils.Hex("#FF2BD6");
        private static readonly Color Violet = BuilderUtils.Hex("#8A5CFF");

        [MenuItem("NRB/Build Gauntlet Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Gauntlet scene already exists; not overwriting it. Use 'Build Gauntlet Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Gauntlet Scene (overwrite)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(SandboxPath, ScenePath))
            {
                Debug.LogError("[NRB] Couldn't copy the Sandbox scene.");
                return;
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // ---- The Sandbox's test pieces go ----
            foreach (var root in scene.GetRootGameObjects())
            {
                string n = root.name;
                if (n.StartsWith("Dummy") || n == "Enemies" || n.StartsWith("FriendBot"))
                    Object.DestroyImmediate(root);
            }
            foreach (var enemy in Object.FindObjectsByType<Enemies.EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(enemy.gameObject);

            var level = GameObject.Find("Level").transform;
            Shrink(level);
            var layouts = BuildLayouts(level);
            AddNeon(level);

            // ---- Systems: prompt, director (death + restart), title card, death line ----
            var promptPrefab = StagePromptBuilder.Ensure(); // the stages' own prompt box (the tutorial's is wider)
            TutorialPrompt prompt = null;
            if (promptPrefab != null) prompt = ((GameObject)PrefabUtility.InstantiatePrefab(promptPrefab)).GetComponent<TutorialPrompt>();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var director = new GameObject("StageDirector").AddComponent<StageDirector>();
            BuilderUtils.SetRef(director, "player", player);
            BuilderUtils.SetRef(director, "prompt", prompt);
            var directorSo = new SerializedObject(director);
            directorSo.FindProperty("storyCheckpoint").boolValue = false; // the Gauntlet isn't a story save point
            directorSo.ApplyModifiedPropertiesWithoutUndo();
            StageBuildKit.EnsureDialogueBox();
            StageBuildKit.AddTitleCard(Title);
            StageBuildKit.AddDeathLine();
            // Kruft drops in from above the middle.
            var spawn = GameObject.Find("PlayerSpawn");
            if (spawn != null) spawn.transform.position = new Vector3(0f, 6f, 0f);
            if (player != null) player.transform.position = new Vector3(0f, 6f, 0f);

            // ---- The waves ----
            var run = EnsureRun();
            var spawnRoot = new GameObject("EnemySpawns").transform;
            var left = new GameObject("Spawn_Left").transform;
            left.SetParent(spawnRoot, false);
            left.position = new Vector3(-HalfWidth + 2.5f, 9f, 0f);
            var right = new GameObject("Spawn_Right").transform;
            right.SetParent(spawnRoot, false);
            right.position = new Vector3(HalfWidth - 2.5f, 9f, 0f);

            var gauntlet = new GameObject("GauntletDirector").AddComponent<GauntletDirector>();
            BuilderUtils.SetRef(gauntlet, "run", run);
            BuilderUtils.SetRef(gauntlet, "player", player);
            BuilderUtils.SetRef(gauntlet, "prompt", prompt);
            BuilderUtils.SetRef(gauntlet, "packs", Object.FindAnyObjectByType<HealthPackSpawner>());
            BuilderUtils.SetRefArray(gauntlet, "layouts", layouts);
            BuilderUtils.SetRefArray(gauntlet, "spawnPoints", new Object[] { left, right });

            // Round 1's music from the start (the director switches it per round).
            var clock = Object.FindAnyObjectByType<BeatClock>();
            var firstMap = run.Rounds.Length > 0 ? run.Rounds[0].music : null;
            if (clock != null && firstMap != null)
            {
                BuilderUtils.SetRef(clock, "beatMap", firstMap);
                clock.GetComponent<AudioSource>().clip = firstMap.Clip;
            }

            EditorSceneManager.SaveScene(scene);
            SandboxSceneBuilder.AddToBuildSettings(ScenePath);
            PointMainMenuHere();
            Debug.Log("[NRB] Built " + ScenePath);
        }

        // ---------- Arena size and camera ----------

        /// <summary>
        /// Narrows the copied Sandbox arena to ±HalfWidth (its floor, walls and full-width decoration were built for
        /// ±20) and pulls the camera back to CameraDistance, clamped to the new walls.
        /// </summary>
        private static void Shrink(Transform level)
        {
            const float sandboxHalf = 20f;
            float k = HalfWidth / sandboxHalf;
            var floor = level.Find("Floor");
            if (floor != null) floor.localScale = new Vector3(HalfWidth * 2f, floor.localScale.y, floor.localScale.z);
            var wallLeft = level.Find("Wall_Left");
            if (wallLeft != null) wallLeft.position = new Vector3(-HalfWidth - 0.5f, wallLeft.position.y, wallLeft.position.z);
            var wallRight = level.Find("Wall_Right");
            if (wallRight != null) wallRight.position = new Vector3(HalfWidth + 0.5f, wallRight.position.y, wallRight.position.z);
            var deco = level.Find("Decoration");
            if (deco != null)
                foreach (Transform piece in deco)
                    if (piece.localScale.x > 20f) // the full-width back wall and strips
                        piece.localScale = new Vector3(piece.localScale.x * k, piece.localScale.y, piece.localScale.z);

            var cam = Object.FindAnyObjectByType<FX.CameraFollow>();
            if (cam == null) return;
            var so = new SerializedObject(cam);
            var offset = so.FindProperty("offset");
            var o = offset.vector3Value;
            offset.vector3Value = new Vector3(o.x, o.y, -CameraDistance);
            so.FindProperty("arenaMinX").floatValue = -HalfWidth;
            so.FindProperty("arenaMaxX").floatValue = HalfWidth;
            so.FindProperty("minY").floatValue = CameraMinY;
            so.ApplyModifiedPropertiesWithoutUndo();
            var p = cam.transform.position;
            cam.transform.position = new Vector3(p.x, Mathf.Max(p.y, CameraMinY), -CameraDistance);
        }

        // ---------- Platforms ----------

        /// <summary>
        /// Four layouts in the Sandbox's plain neon-slab style (one-way, 0.3 m thick), one per round: A = the Sandbox's
        /// own platforms; B = a staircase rising left to right; C = two towers with an open middle; D = open floor with
        /// two low perches (Leela's stomps). Steps are 2.2-2.5 m apart (jump 3.2). Sized for the ±14 m arena; spawns
        /// drop in at x ±11.5.
        /// </summary>
        private static Object[] BuildLayouts(Transform level)
        {
            var root = new GameObject("Layouts").transform;
            root.SetParent(level, false);
            var mat = BuilderUtils.GetOrCreateMaterial("M_Sandbox_Platform", BuilderUtils.Hex("#1A1640"), Violet * 0.35f);
            int oneWay = LayerMask.NameToLayer("OneWay");

            var a = level.Find("Platforms");
            if (a != null)
            {
                a.name = "Layout_A";
                a.SetParent(root, true);
            }
            var b = Layout(root, "Layout_B", mat, oneWay,
                (-8.5f, 2.2f, 4.5f), (-3f, 4.4f, 4.5f), (2.5f, 6.6f, 4.5f), (8f, 8.8f, 4f));
            var c = Layout(root, "Layout_C", mat, oneWay,
                (-9.5f, 2.5f, 3.5f), (-7f, 5f, 3.5f), (-9.5f, 7.5f, 3.5f),
                (9.5f, 2.5f, 3.5f), (7f, 5f, 3.5f), (9.5f, 7.5f, 3.5f));
            var d = Layout(root, "Layout_D", mat, oneWay,
                (-6f, 2.6f, 3f), (6f, 2.6f, 3f));
            b.SetActive(false);
            c.SetActive(false);
            d.SetActive(false);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false; // switched per round
            return new Object[] { a != null ? a.gameObject : null, b, c, d };
        }

        private static GameObject Layout(Transform parent, string name, Material mat, int layer, params (float x, float y, float w)[] slabs)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            for (int i = 0; i < slabs.Length; i++)
            {
                var (x, y, w) = slabs[i];
                SandboxSceneBuilder.Block("Platform_" + (i + 1), root.transform, new Vector3(x, y - 0.15f, 0f), new Vector3(w, 0.3f, 3f), mat, layer);
                // A neon edge on each slab's front, like the floor's.
                var strip = BuilderUtils.GetOrCreateMaterial("M_Sandbox_StripCyan", Color.black, Cyan * 3f);
                SandboxSceneBuilder.Decor("Edge", root.transform, new Vector3(x, y - 0.02f, -1.52f), new Vector3(w, 0.04f, 0.04f), strip);
            }
            return root;
        }

        // ---------- Neon ----------

        /// <summary>Coloured lamps along the back wall and up the side walls, and vertical neon strips on the walls.</summary>
        private static void AddNeon(Transform level)
        {
            var neon = new GameObject("Neon").transform;
            neon.SetParent(level, false);
            var cyanStrip = BuilderUtils.GetOrCreateMaterial("M_Sandbox_StripCyan", Color.black, Cyan * 3f);
            var magentaStrip = BuilderUtils.GetOrCreateMaterial("M_Sandbox_StripMagenta", Color.black, Magenta * 3f);
            var violetStrip = BuilderUtils.GetOrCreateMaterial("M_Gauntlet_StripViolet", Color.black, Violet * 3f);

            // Vertical strips on the back wall, alternating colours, and on both side walls.
            for (int i = 0; i < 7; i++)
            {
                float x = -12f + i * 4f;
                var mat = i % 3 == 0 ? magentaStrip : i % 3 == 1 ? cyanStrip : violetStrip;
                SandboxSceneBuilder.Decor("Strip_Vertical", neon, new Vector3(x, 6f, 3.2f), new Vector3(0.08f, 9f, 0.05f), mat);
            }
            foreach (float x in new[] { -HalfWidth + 0.05f, HalfWidth - 0.05f })
            {
                SandboxSceneBuilder.Decor("Strip_Wall", neon, new Vector3(x, 5f, -1.5f), new Vector3(0.05f, 10f, 0.08f), x < 0f ? cyanStrip : magentaStrip);
                SandboxSceneBuilder.Decor("Strip_Wall", neon, new Vector3(x, 5f, 1.5f), new Vector3(0.05f, 10f, 0.08f), x < 0f ? magentaStrip : cyanStrip);
            }

            // Lamps: pink low, cyan high, a violet pair over the middle.
            for (int i = 0; i < 4; i++)
            {
                float x = -12f + i * 7f;
                StageBuildKit.PointLight(neon, new Vector3(x, 1.6f, 2f), i % 2 == 0 ? StageBuildKit.LampPink : StageBuildKit.LampCyan, 9f, 4f);
                StageBuildKit.PointLight(neon, new Vector3(x + 3.5f, 11f, 1.5f), i % 2 == 0 ? StageBuildKit.LampCyan : StageBuildKit.LampPink, 12f, 5f);
            }
            StageBuildKit.PointLight(neon, new Vector3(-3f, 7f, -1f), Violet, 10f, 3f);
            StageBuildKit.PointLight(neon, new Vector3(3f, 7f, -1f), Violet, 10f, 3f);
        }

        // ---------- The run (approved outline 2026-12-03) ----------

        /// <summary>Creates Data/Gauntlet/GauntletRun.asset once (later rebuilds keep hand edits).</summary>
        private static GauntletRun EnsureRun()
        {
            var run = AssetDatabase.LoadAssetAtPath<GauntletRun>(RunPath);
            if (run != null) return run;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Gauntlet")) AssetDatabase.CreateFolder("Assets/_Project/Data", "Gauntlet");
            run = ScriptableObject.CreateInstance<GauntletRun>();
            run.EditorSetRounds(new[]
            {
                Round("section3",
                    Wave(G("Stan", 1, 2)),
                    Wave(G("Leela", 1, 2), G("George", 1, 1)),
                    Wave(G("Mike", 1, 2), G("Stan", 1, 2)),
                    BossWave("George", G("George", 1, 2))),
                Round("section_2",
                    Wave(G("Stan", 2, 2), G("Leela", 2, 1)),
                    Wave(G("Mike", 2, 2), G("George", 2, 2)),
                    Wave(G("Leela", 2, 3), G("Mike", 2, 2)),
                    BossWave("Mike", G("Mike", 3, 1), G("Leela", 2, 1))),
                Round("background_1",
                    Wave(G("Stan", 3, 2), G("Mike", 3, 2)),
                    Wave(G("George", 3, 2), G("Leela", 3, 2), G("Stan", 3, 1)),
                    Wave(G("Stan", 3, 2), G("Mike", 3, 2), G("Leela", 3, 2)),
                    BossWave("Stan", G("Stan", 3, 2))),
                Round("Stage_4",
                    Wave(G("George", 3, 2), G("Mike", 3, 2), G("Leela", 3, 1)),
                    Wave(G("Stan", 3, 2), G("George", 3, 2), G("Leela", 3, 2)),
                    Wave(G("Stan", 3, 2), G("Mike", 3, 2), G("George", 3, 2), G("Leela", 3, 1)),
                    BossWave("Leela", G("Leela", 3, 2))),
            });
            AssetDatabase.CreateAsset(run, RunPath);
            AssetDatabase.SaveAssets();
            return run;
        }

        private static GauntletRun.Round Round(string track, params GauntletRun.Wave[] waves) =>
            new GauntletRun.Round { music = AssetDatabase.LoadAssetAtPath<BeatMap>(Maps + track + "_BeatMap.asset"), waves = waves };

        private static GauntletRun.Wave Wave(params GauntletRun.Group[] groups) => new GauntletRun.Wave { enemies = groups };

        private static GauntletRun.Wave BossWave(string boss, params GauntletRun.Group[] goons)
        {
            var groups = new GauntletRun.Group[goons.Length + 1];
            groups[0] = new GauntletRun.Group { prefab = Load(Bosses + "Boss_" + boss + ".prefab"), count = 1 };
            for (int i = 0; i < goons.Length; i++) groups[i + 1] = goons[i];
            return new GauntletRun.Wave { boss = true, enemies = groups };
        }

        private static GauntletRun.Group G(string mech, int stage, int count) =>
            new GauntletRun.Group { prefab = Load(Grunts + mech + "'s Grunt " + stage + ".prefab"), count = count };

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) Debug.LogWarning("[NRB] Missing prefab " + path);
            return prefab;
        }

        // ---------- Main menu ----------

        /// <summary>The main menu's Gauntlet button loads this scene (it loaded the Sandbox until now).</summary>
        private static void PointMainMenuHere()
        {
            const string menuPath = "Assets/_Project/Scenes/MainMenu.unity";
            var menu = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Additive);
            foreach (var root in menu.GetRootGameObjects())
                foreach (var mainMenu in root.GetComponentsInChildren<MainMenu>(true))
                {
                    var so = new SerializedObject(mainMenu);
                    so.FindProperty("gauntletScene").stringValue = "Gauntlet";
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);
            EditorSceneManager.CloseScene(menu, true);
        }
    }
}
