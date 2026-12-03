using UnityEditor;
using UnityEditor.SceneManagement;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Level;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage4.unity, the final stage (developer design 2026-12-02; docs/levels/stage4.md): a foundry hall
    /// (the developer's foundry picture far behind, furnace glow on the floor). Kruft walks in with Chez following, then
    /// Boss Leela on the floor with Mackie caged on a lift in the right corner. Below half health she rides the lift up
    /// with the cage and a three-tier tower crashes down (each tier: the four mechs' grunts of that stage); she watches
    /// from the top until they're beaten, then leaps down with two of her stage 3 grunts (Story/LeelaFinale).
    /// Dialogue, Mackie's rescue and the ending come later. Music: tense (the tutorial villain track) until her intro ends, then Stage_4; background_2 for the ending.
    /// Created ONCE: "NRB/Build Stage 4 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage4SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage4.unity";
        /// <summary>Placeholder title until the stage is named.</summary>
        public const string Title = "THE FOUNDRY"; // developer 2026-12-03
        // The level opens on the tutorial's tense villain music; the Stage 4 track starts when Leela's intro ends
        // (developer 2026-12-02).
        private const string MusicPath = "Assets/_Project/Audio/Music/tense.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/tense_BeatMap.asset";
        private const string FightBeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/Stage_4_BeatMap.asset";
        private const string Backdrop = "Assets/_Project/Art/Background/bg_foundry.png";
        private const string BackdropMat = "Assets/_Project/Art/Materials/M_Backdrop_Foundry.mat";
        private const string BossLeela = "Assets/_Project/Prefabs/Boss_Leela.prefab";

        // The developer's layout (2026-12-02): a shorter hall, door at 13.8, walls at 10.4 / 64.8.
        private const float MinX = 10.89f;
        private const float MaxX = 64.29f;
        private const float EntranceX = 13.79f;
        private const float WalkInToX = 19.4f;

        [MenuItem("NRB/Build Stage 4 Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Stage 4 scene already exists; not overwriting it. Use 'Build Stage 4 Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Stage 4 Scene (overwrite)")]
        public static void Build()
        {
            var scene = Begin();
            var level = new GameObject("Level").transform;

            // ---- The foundry hall ----
            IndoorHall(level, MinX, MaxX, "FoundryWall", Backdrop, BackdropMat, new Color(1f, 0.6f, 0.45f), floorFromTop: 0.885f, tint: 1.3f, beatPulse: 0f);
            // The tower reaches 15 m: hang the work lights above it instead of in the middle of level 2.
            var workLights = level.Find("WorkLights");
            if (workLights != null)
            {
                foreach (Transform lamp in workLights) lamp.position += Vector3.up * 8f;
                foreach (var light in workLights.GetComponentsInChildren<Light>(true)) light.range = 22f;
            }
            var props = Group("Props", level);
            Prop("Tank", props, new Vector3(21.35f, 0.7f, 4.94f), new Vector3(0f, 0f, 0f));
            Prop("AC_Side", props, new Vector3(32.7f, 0.45f, 2.5f), new Vector3(0f, 180f, 0f));
            // Furnace glow spilling across the floor (the picture's furnaces are behind it).
            var glow = Group("FurnaceGlow", level);
            foreach (float x in new[] { 22f, 33.92f, 44.82f, 54f })
            {
                PointLight(glow, new Vector3(x, 1.2f, 2.6f), new Color(1f, 0.35f, 0.15f), 9f, 5f);
                glow.GetChild(glow.childCount - 1).gameObject.AddComponent<NeonRhythmBrawl.FX.LightFlicker>();
            }

            // ---- Phase 1: Leela on the floor, Mackie caged on the lift in the right corner ----
            var lift = BuildLift(level);
            var cage = BuildCage(lift);
            var fights = Group("Fights", level);
            var boss = Fight("E1_BossLeela", fights, 0f, new[] { ArenaGateX }, 20f, MaxX, 26f, 64f,
                (BossLeela, new Vector3(58f, 0f, 0f)),
                (Grunts + "Leela's Grunt 3.prefab", lift.position + new Vector3(EscortLeftOnLift, 0f, 0f)),
                (Grunts + "Leela's Grunt 3.prefab", lift.position + new Vector3(EscortRightOnLift, 0f, 0f)));
            var bossEnemies = boss.GetComponentsInChildren<EnemyController>(true);
            var leela = bossEnemies[0];
            var escorts = new[] { bossEnemies[1], bossEnemies[2] };
            escorts[0].name = "Escort_Leela's Grunt 3 (1)";
            escorts[1].name = "Escort_Leela's Grunt 3 (2)";
            foreach (var escort in escorts) escort.gameObject.SetActive(false);

            // ---- Phase 2: the tower (built in place; LeelaFinale hides it above the hall until it drops) ----
            var tower = Group("Tower", level);
            var t1 = Tier(tower, 1, Tier1Y, Step1X, new[] { 32f, 39f, 46f, 53f });
            var t2 = Tier(tower, 2, Tier2Y, Step2X, new[] { 30f, 37f, 44f, 51f });
            var t3 = Tier(tower, 3, TopY, Step3X, new[] { 33f, 40f, 47f, 52f });
            // These move at runtime: static batching would leave their meshes behind.
            foreach (var moving in new[] { tower, lift })
                foreach (var t in moving.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            // Final stage: no exit (Mackie's rescue and the ending come later).
            Systems(MinX, MaxX, 3.6f, 16.5f, new Vector3(EntranceX + 4f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(EntranceX, 0.05f, 0f),
                // Only her fight: the levels clearing don't show GO! (developer 2026-12-03).
                new[] { boss }, null, Title);
            WalkInEntrance(EntranceX, 0f, WalkInToX);

            var chez = FriendBot(level, "FriendBot_Legs", new Vector3(EntranceX - 0.8f, 0f, 0.6f), 1);
            AddFollower(chez, true);

            // ---- The finale's script ----
            var go = new GameObject("LeelaFinale");
            go.transform.SetParent(StoryRoot(), false);
            var finale = go.AddComponent<NeonRhythmBrawl.Story.LeelaFinale>();
            BuilderUtils.SetRef(finale, "player", Object.FindAnyObjectByType<NeonRhythmBrawl.Player.PlayerController>());
            BuilderUtils.SetRef(finale, "dialogue", EnsureDialogueBox());
            BuilderUtils.SetRef(finale, "leela", leela);
            BuilderUtils.SetRef(finale, "lift", lift);
            BuilderUtils.SetRef(finale, "cage", cage);
            BuilderUtils.SetRefArray(finale, "tiers", new Object[] { t1.root, t2.root, t3.root });
            BuilderUtils.SetRefArray(finale, "escorts", escorts);
            BuilderUtils.SetRef(finale, "landSound", AssetDatabase.LoadAssetAtPath<AudioClip>(LandSoundPath));
            var focus = new GameObject("DropFocus").transform;
            focus.SetParent(go.transform, false);
            focus.position = new Vector3(44f, 7.5f, 0f);
            BuilderUtils.SetRef(finale, "dropFocus", focus);
            var so = new SerializedObject(finale);
            so.FindProperty("liftTopY").floatValue = TopY + 1.4f;
            so.FindProperty("leelaLanding").vector3Value = new Vector3(56f, TopY, 0f);
            so.FindProperty("leelaOnLift").floatValue = LeelaOnLift;
            var onLift = so.FindProperty("escortsOnLift");
            onLift.arraySize = 2;
            onLift.GetArrayElementAtIndex(0).floatValue = EscortLeftOnLift;
            onLift.GetArrayElementAtIndex(1).floatValue = EscortRightOnLift;
            var landings = so.FindProperty("escortLandings");
            landings.arraySize = 2;
            landings.GetArrayElementAtIndex(0).vector3Value = new Vector3(52.5f, TopY, 0f);
            landings.GetArrayElementAtIndex(1).vector3Value = new Vector3(58.5f, TopY, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            AddLeelaIntro();
            AddStory();
            // The final stage: nothing after Leela (the ending takes over).
            var stageDirector = Object.FindAnyObjectByType<StageDirector>();
            if (stageDirector != null)
            {
                var dso = new SerializedObject(stageDirector);
                dso.FindProperty("clearPrompt").stringValue = "";
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
            Save(scene, ScenePath);
        }

        /// <summary>Adds the finale's lines and the ending to the open Stage 4 scene without touching anything else.</summary>
        [MenuItem("NRB/Stage 4/Add Story")]
        public static void AddStoryMenu()
        {
            if (AddStory()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>
        /// Developer script 2026-12-02: Leela's lines when she retreats and when she comes back (on LeelaFinale), and
        /// the ending (Story/Ending, the director's boss outro): her last words, Mackie's cage bursts, the three talk,
        /// then walk home as the camera rises and the screen fades to black (back to the main menu, story completed).
        /// </summary>
        internal static bool AddStory()
        {
            var finale = Object.FindAnyObjectByType<NeonRhythmBrawl.Story.LeelaFinale>(FindObjectsInactive.Include);
            var cage = GameObject.Find("Level/Lift/Cage_Mackie");
            if (finale == null || cage == null)
            {
                Debug.LogError("[NRB] Needs Story/LeelaFinale and Level/Lift/Cage_Mackie (NRB/Build Stage 4 Scene).");
                return false;
            }
            BuilderUtils.SetRef(finale, "retreatLines", Lines("Stage4_Leela_Retreat",
                ("Speaker_Leela", "*Huff Huff*"),
                ("Speaker_Leela", "I need a break..")));
            BuilderUtils.SetRef(finale, "returnLines", Lines("Stage4_Leela_Return",
                ("Speaker_Leela", "Alright! I have healed enough!"),
                ("Speaker_Leela", "Time to get back into this!")));

            var existing = GameObject.Find("Story/Ending");
            if (existing != null)
            {
                SetEndSong(existing.GetComponent<NeonRhythmBrawl.Story.FinaleEndingCutscene>());
                Debug.Log("[NRB] Story/Ending is already in the scene (end song set).");
                return true;
            }
            var go = new GameObject("Ending");
            go.transform.SetParent(StoryRoot(), false);
            var ending = go.AddComponent<NeonRhythmBrawl.Story.FinaleEndingCutscene>();
            WireCutscene(ending, Lines("Stage4_Ending",
                ("Speaker_FlyingBot", "Sure glad it's over.."),
                ("Speaker_LeggedBot", "They were gonna be so mean to us"),
                ("Speaker_Player", "Okay bots.. let's get back to the workshop"),
                ("Speaker_Player", "We got work to do")));
            BuilderUtils.SetRef(ending, "bossLines", Lines("Stage4_Leela_Defeated",
                ("Speaker_Leela", "Nooooooo!"),
                ("Speaker_Leela", "We were so close to being lazy!")));
            BuilderUtils.SetRef(ending, "mackie", cage.GetComponentInChildren<NeonRhythmBrawl.Friends.FriendBot>(true));
            var parts = new System.Collections.Generic.List<Object>();
            foreach (Transform child in cage.transform)
                if (child.GetComponent<NeonRhythmBrawl.Friends.FriendBot>() == null && child.GetComponent<Light>() == null) parts.Add(child);
            BuilderUtils.SetRefArray(ending, "cageParts", parts.ToArray());
            BuilderUtils.SetRef(ending, "cageLight", cage.GetComponentInChildren<Light>(true));
            BuilderUtils.SetRef(ending, "breakSound", AssetDatabase.LoadAssetAtPath<AudioClip>(LandSoundPath));
            SetEndSong(ending);
            var director = Object.FindAnyObjectByType<StageDirector>(FindObjectsInactive.Include);
            if (director != null) BuilderUtils.SetRef(director, "bossOutro", ending);
            return true;
        }

        private const string EndSongPath = "Assets/_Project/Data/Audio/BeatMaps/background_2_BeatMap.asset";

        /// <summary>The chill track (background_2, developer 2026-12-02) plays once Leela is beaten.</summary>
        private static void SetEndSong(NeonRhythmBrawl.Story.FinaleEndingCutscene ending)
        {
            if (ending == null) return;
            BuilderUtils.SetRef(ending, "endSong", AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Core.BeatMap>(EndSongPath));
        }

        /// <summary>Adds Leela's pre-fight talk to the open Stage 4 scene without touching anything else.</summary>
        [MenuItem("NRB/Stage 4/Add Leela Intro")]
        public static void AddLeelaIntroMenu()
        {
            if (AddLeelaIntro()) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>
        /// Leela waits dormant until she's 30% into the screen, then the talk (developer lines 2026-12-02) with Mackie
        /// caged behind her, then the fight starts.
        /// </summary>
        internal static bool AddLeelaIntro()
        {
            var lines = Lines("Stage4_Leela_Intro",
                ("Speaker_FlyingBot", "Master! Chez! I'm gonna be rescued!"),
                ("Speaker_Leela", "No! No! No! You are ruining everything!"),
                ("Speaker_Player", "You okay there, Mac?"),
                ("Speaker_Player", "That cage looks stronger!"),
                ("Speaker_FlyingBot", "She was bragging this cage is like unrinsed dishes"),
                ("Speaker_FlyingBot", "Sticky and stinky!"),
                ("Speaker_FlyingBot", "That they were gonna make me wash!"),
                ("Speaker_Leela", "Hahaha and you will!"),
                ("Speaker_Leela", "And I'm taking that little cheese back once you're taken down!"),
                ("Speaker_LeggedBot", "(Makes robotic angry face)"));
            var intro = AddBossIntro("Level/Fights/E1_BossLeela", "BossIntro_Leela", lines);
            if (intro == null) return false;
            BuilderUtils.SetRef(intro, "fightSong", AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Core.BeatMap>(FightBeatMapPath));
            return true;
        }

        // ---------- Layout ----------

        private const string Grunts = "Assets/_Project/Prefabs/Grunts/";
        private const string LandSoundPath = "Assets/_Project/Audio/SFX/SciFi/explosionCrunch_000.ogg";
        private const float ArenaGateX = 22f;
        private const float TowerMinX = 24f, TowerMaxX = 60f;
        // 4.4 m apart: more than a jump (3.2), so each climb is by its step 2.2 m below the tier, and an enemy's
        // sight (3 m up or down) stays on its own tier until Kruft gets there.
        private const float Tier1Y = 4.4f, Tier2Y = 8.8f, TopY = 13.2f;
        // Each step's left end (3.5 m wide): level 1's in the middle and level 2's on the right (the developer's
        // placement 2026-12-02), the top's on the left.
        private const float Step1X = 43.85f, Step2X = 55.29f, Step3X = 25f;
        private const float LiftX = 57.92f, LiftZ = 3.8f;
        // On the lift (x from its centre; the deck is 5.4 wide): the cage on the left (developer 2026-12-02), Leela just
        // right of it, one escort beyond the cage and one beyond her.
        private const float CageOnLift = -1.08f, LeelaOnLift = 0.5f, EscortLeftOnLift = -2.35f, EscortRightOnLift = 1.9f;
        private static readonly string[] Mechs = { "Stan", "Mike", "George", "Leela" };

        /// <summary>
        /// One tier: a one-way floor from TowerMinX to TowerMaxX in 6 m slabs with a violet front edge, the step up to
        /// it (2.2 m below, at one end; the steps alternate ends so the climb zig-zags) with a cyan lamp, and its fight:
        /// the four mechs' stage-N grunts, which patrol the tier once it lands and fight when Kruft gets up there.
        /// No gates: the boss fight's gate and camera lock already hold the arena.
        /// </summary>
        private static (Transform root, Encounter fight) Tier(Transform tower, int n, float y, float stepX, float[] gruntXs)
        {
            var root = Group("Tier_" + n, tower);
            for (float x = TowerMinX; x < TowerMaxX - 0.01f; x += 6f)
                Platform("Floor_" + x, root, x, Mathf.Min(x + 6f, TowerMaxX), y, struts: Mathf.Approximately((x - TowerMinX) % 12f, 0f));
            SandboxSceneBuilder.Decor("Strip_Edge", root, new Vector3((TowerMinX + TowerMaxX) / 2f, y - 0.06f, -0.8f),
                new Vector3(TowerMaxX - TowerMinX, 0.06f, 0.05f), VioletStrip);
            float stepY = y - 2.2f;
            Platform("Step_Up", root, stepX, stepX + 3.5f, stepY, struts: false);
            if (n > 1) StepPack(root.Find("Step_Up"), stepX + 1.75f, stepY);
            PointLight(root, new Vector3(stepX + 1.75f, stepY + 1.2f, -0.5f), LampCyan, 5f, 4f);

            var enemies = new (string, Vector3)[gruntXs.Length];
            for (int i = 0; i < gruntXs.Length; i++)
                enemies[i] = (Grunts + Mechs[i % Mechs.Length] + "'s Grunt " + n + ".prefab", new Vector3(gruntXs[i], y, 0f));
            var fight = Fight("Fight_Level" + n, root, y, new float[0], 20f, MaxX, TowerMinX, TowerMaxX, enemies);
            AddLevelLock(fight, y);
            return (root, fight);
        }

        /// <summary>
        /// A health pack that also fills stamina, on the step up out of a cleared level (developer 2026-12-02). It's under
        /// the step, which LeelaFinale shows only once the level below is cleared, so the pack appears with it.
        /// </summary>
        private static void StepPack(Transform step, float x, float stepY)
        {
            var go = new GameObject("HealthAndStaminaPack");
            go.transform.SetParent(step, false);
            go.transform.position = new Vector3(x, stepY + 0.6f, 0f);
            go.AddComponent<PlacedHealthPack>();
            var so = new SerializedObject(go.GetComponent<PlacedHealthPack>());
            so.FindProperty("refillsStamina").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("NRB/Stage 4/Add Step Packs")]
        public static void AddStepPacksMenu()
        {
            int added = 0;
            for (int n = 2; n <= 3; n++)
            {
                var step = GameObject.Find("Level/Tower/Tier_" + n + "/Step_Up");
                if (step == null || step.transform.Find("HealthAndStaminaPack") != null) continue;
                var b = step.transform.Find("Collider").GetComponent<Collider>().bounds;
                StepPack(step.transform, b.center.x, b.max.y);
                added++;
            }
            if (added > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[NRB] Step packs added: " + added);
        }

        /// <summary>Adds the level locks to the open Stage 4 scene's tiers (skips tiers that have them).</summary>
        [MenuItem("NRB/Stage 4/Add Level Locks")]
        public static void AddLevelLocksMenu()
        {
            int added = 0;
            for (int n = 1; n <= 3; n++)
            {
                var go = GameObject.Find("Level/Tower/Tier_" + n + "/Fight_Level" + n);
                var fight = go != null ? go.GetComponent<Encounter>() : null;
                if (fight == null || go.transform.Find("Gate_Floor") != null) continue;
                AddLevelLock(fight, go.GetComponent<Collider>().bounds.min.y);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
                added++;
            }
            if (added > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[NRB] Level locks added to " + added + " tier(s).");
        }

        /// <summary>
        /// Locks a tier while its fight is on (developer 2026-12-02: once on a level, nobody leaves it): magenta walls at
        /// both ends (up to just under the next tier) and an invisible solid floor just under the one-way top, so
        /// dropping through lands on it. The fight starts only when Kruft stands on the tier (LeelaFinale), never by
        /// its trigger (which he'd cross mid-jump, closing the floor on him).
        /// </summary>
        private static void AddLevelLock(Encounter fight, float y)
        {
            const float wallHeight = 4.1f;
            var gates = new System.Collections.Generic.List<Object>();
            foreach (float x in new[] { TowerMinX - 0.15f, TowerMaxX + 0.15f })
            {
                var wall = SandboxSceneBuilder.Block(x < 40f ? "Gate_Left" : "Gate_Right", fight.transform,
                    new Vector3(x, y + wallHeight / 2f, 0.5f), new Vector3(0.3f, wallHeight, 2.5f), GateMat, Ground);
                wall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                gates.Add(wall);
            }
            var floor = SandboxSceneBuilder.Block("Gate_Floor", fight.transform,
                new Vector3((TowerMinX + TowerMaxX) / 2f, y - 0.13f, 0.5f), new Vector3(TowerMaxX - TowerMinX, 0.18f, 2.5f), GateMat, Ground);
            Object.DestroyImmediate(floor.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(floor.GetComponent<MeshFilter>());
            gates.Add(floor);
            foreach (var g in gates) { ((GameObject)g).isStatic = false; ((GameObject)g).SetActive(false); }
            BuilderUtils.SetRefArray(fight, "gates", gates.ToArray());
            var so = new SerializedObject(fight);
            so.FindProperty("beginOnEnter").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The lift in the right corner, behind the play plane: a deck on two neon rails up to the top.</summary>
        private static Transform BuildLift(Transform level)
        {
            var root = Group("Lift", level);
            root.position = new Vector3(LiftX, 0f, LiftZ);
            SandboxSceneBuilder.Decor("Deck", root, new Vector3(LiftX, -0.15f, LiftZ), new Vector3(5.4f, 0.3f, 1.8f), PanelDark);
            SandboxSceneBuilder.Decor("Deck_Strip", root, new Vector3(LiftX, 0f, LiftZ - 0.92f), new Vector3(5.4f, 0.05f, 0.04f), MagentaStrip);
            var rails = Group("LiftRails", level);
            foreach (float dx in new[] { -2.9f, 2.9f })
                SandboxSceneBuilder.Decor("Rail", rails, new Vector3(LiftX + dx, 9f, LiftZ + 0.6f), new Vector3(0.12f, 18f, 0.12f), CyanStrip);
            return root;
        }

        /// <summary>Mackie (FriendBot_Arms) in a small bar cage standing on the lift, lit magenta.</summary>
        private static Transform BuildCage(Transform lift)
        {
            var root = Group("Cage_Mackie", lift);
            root.position = lift.position + new Vector3(CageOnLift, 0f, 0f);
            Vector3 c = root.position;
            const float half = 0.8f, height = 1.7f, spacing = 0.27f;
            var barMat = BuilderUtils.GetOrCreateMaterial("M_Cage_Bars", BuilderUtils.Hex("#3A3D48"), BuilderUtils.Hex("#FF2BD6") * 0.25f);
            FriendBot(root, "FriendBot_Arms", c + new Vector3(0f, 0.1f, 0f), -1);
            var bars = Group("Bars", root);
            for (float b = -half; b <= half + 0.001f; b += spacing)
            {
                SandboxSceneBuilder.Decor("Front", bars, c + new Vector3(b, height / 2f, -half), new Vector3(0.05f, height, 0.05f), barMat);
                SandboxSceneBuilder.Decor("Back", bars, c + new Vector3(b, height / 2f, half), new Vector3(0.05f, height, 0.05f), barMat);
                SandboxSceneBuilder.Decor("Side", bars, c + new Vector3(-half, height / 2f, b), new Vector3(0.05f, height, 0.05f), barMat);
                SandboxSceneBuilder.Decor("Side", bars, c + new Vector3(half, height / 2f, b), new Vector3(0.05f, height, 0.05f), barMat);
            }
            SandboxSceneBuilder.Decor("Base", root, c + new Vector3(0f, 0.05f, 0f), new Vector3(1.7f, 0.1f, 1.7f), PanelDark);
            SandboxSceneBuilder.Decor("Lid", root, c + new Vector3(0f, height + 0.06f, 0f), new Vector3(1.7f, 0.12f, 1.7f), PanelDark);
            SandboxSceneBuilder.Decor("LidStrip", root, c + new Vector3(0f, height, -half - 0.06f), new Vector3(1.7f, 0.05f, 0.04f), MagentaStrip);
            PointLight(root, c + new Vector3(0f, 1.2f, -1.2f), BuilderUtils.Hex("#FF2BD6"), 4f, 4f);
            return root;
        }
    }
}
