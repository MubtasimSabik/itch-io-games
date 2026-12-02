using UnityEditor;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage4.unity as a DUMMY (developer, 2026-12-02: "generate a dummy Stage 4 so I can see how it
    /// looks"): the final stage, indoors in a foundry with the developer's foundry picture (Art/Background/
    /// bg_foundry.png, graded from _SourcePacks/foundry.png) as its back wall and furnace glow on the floor. Kruft walks
    /// in with Chez following; a short approach, then Boss Leela's arena (the final boss; spawning grunts mid-fight,
    /// her dialogue and Mackie's rescue come later). Music: neon_pump_130bpm_loop (the plan's Stage 4 track).
    /// Created ONCE: "NRB/Build Stage 4 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage4SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage4.unity";
        /// <summary>Placeholder title until the stage is named.</summary>
        public const string Title = "STAGE 4";
        private const string MusicPath = "Assets/_Project/Audio/Music/neon_pump_130bpm_loop.wav";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/neon_pump_130bpm_loop_BeatMap.asset";
        private const string Backdrop = "Assets/_Project/Art/Background/bg_foundry.png";
        private const string BackdropMat = "Assets/_Project/Art/Materials/M_Backdrop_Foundry.mat";
        private const string BossLeela = "Assets/_Project/Prefabs/Boss_Leela.prefab";

        private const float MinX = -4f;
        private const float MaxX = 70f;
        private const float EntranceX = -2.6f;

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
            IndoorHall(level, MinX, MaxX, "FoundryWall", Backdrop, BackdropMat, new Color(1f, 0.6f, 0.45f), floorFromTop: 0.885f, tint: 1.3f, beatPulse: 0.3f);
            var props = Group("Props", level);
            Prop("Tank", props, new Vector3(8f, 0.7f, 2.3f), new Vector3(0f, 0f, 0f));
            Prop("AC_Side", props, new Vector3(14f, 0f, 2.5f), new Vector3(0f, 180f, 0f));
            Prop("Pipe_2", props, new Vector3(64f, 0.3f, 2.6f), new Vector3(0f, 180f, 0f));
            // Furnace glow spilling across the floor (the picture's furnaces are behind it).
            var glow = Group("FurnaceGlow", level);
            for (float x = 6f; x < MaxX; x += 16f)
            {
                PointLight(glow, new Vector3(x, 1.2f, 2.6f), new Color(1f, 0.35f, 0.15f), 9f, 5f);
                glow.GetChild(glow.childCount - 1).gameObject.AddComponent<NeonRhythmBrawl.FX.LightFlicker>();
            }

            // ---- Leela's arena ----
            var platforms = Group("Platforms", level);
            Platform("Arena_Perch_L", platforms, 30f, 34f, 2.6f);
            Platform("Arena_Perch_R", platforms, 52f, 56f, 2.6f);
            var fights = Group("Fights", level);
            var boss = Fight("E1_BossLeela", fights, 0f, new[] { 22f }, 20f, MaxX, 26f, 64f,
                (BossLeela, new Vector3(58f, 0f, 0f)));

            // Final stage: no exit yet (Mackie's rescue and the ending come later).
            Systems(MinX, MaxX, 3.6f, 8f, new Vector3(4f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(EntranceX, 0.05f, 0f),
                new[] { boss }, null, Title);
            WalkInEntrance(EntranceX, 0f, 3f);

            var chez = FriendBot(level, "FriendBot_Legs", new Vector3(EntranceX - 0.8f, 0f, 0.6f), 1);
            AddFollower(chez, true);

            Save(scene, ScenePath);
        }
    }
}
