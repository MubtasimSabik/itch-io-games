using UnityEditor;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage3.unity as a PLACEHOLDER (developer, 2026-12-02: Stages 3 and 4 are indoors, industrial; "set
    /// up the transition, we'll design it later"): an indoor factory hall with the developer's factory picture
    /// (Art/Background/bg_factory.png, graded from _SourcePacks/factory.png) as its back wall. Kruft walks in through a
    /// door with Chez following; no fights yet, so the exit door to Stage 4 is open from the start.
    /// Replace the layout when Stage 3 is designed (docs/levels/stage3.md).
    /// Created ONCE: "NRB/Build Stage 3 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage3SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage3.unity";
        /// <summary>Placeholder title until the stage is designed and named.</summary>
        public const string Title = "STAGE 3";
        private const string MusicPath = "Assets/_Project/Audio/Music/background_1.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/background_1_BeatMap.asset";
        private const string Backdrop = "Assets/_Project/Art/Background/bg_factory.png";
        private const string BackdropMat = "Assets/_Project/Art/Materials/M_Backdrop_Factory.mat";

        private const float MinX = -4f;
        private const float MaxX = 60f;
        private const float EntranceX = -2.6f;

        [MenuItem("NRB/Build Stage 3 Scene")]
        public static void BuildOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[NRB] Stage 3 scene already exists; not overwriting it. Use 'Build Stage 3 Scene (overwrite)' to start over.");
                return;
            }
            Build();
        }

        [MenuItem("NRB/Build Stage 3 Scene (overwrite)")]
        public static void Build()
        {
            var scene = Begin();
            var level = new GameObject("Level").transform;

            // ---- Placeholder layout: one factory hall ----
            IndoorHall(level, MinX, MaxX, "FactoryWall", Backdrop, BackdropMat, new Color(1f, 0.85f, 0.65f), floorFromTop: 0.733f, tint: 1.25f, beatPulse: 0.25f);
            var props = Group("Props", level);
            Prop("Tank", props, new Vector3(10f, 0.7f, 2.3f), new Vector3(0f, 0f, 0f));
            Prop("Lootbox", props, new Vector3(18f, 0f, 2.2f), new Vector3(0f, 170f, 0f));
            Prop("Lootbox", props, new Vector3(19.2f, 0f, 2.4f), new Vector3(0f, 200f, 0f));
            Prop("AC_Stacked", props, new Vector3(30f, 0f, 2.3f), new Vector3(0f, 180f, 0f));
            Prop("Pipe_2", props, new Vector3(42f, 0.3f, 2.6f), new Vector3(0f, 180f, 0f));
            Platform("Catwalk", props, 24f, 30f, 2.6f);

            var exit = Exit(level, "Stage4", new Vector3(MaxX - 1.7f, 0f, 0f));

            Systems(MinX, MaxX, 3.6f, 8f, new Vector3(4f, 3.8f, 0f), MusicPath, BeatMapPath, new Vector3(EntranceX, 0.05f, 0f),
                new Level.Encounter[0], exit, Title);
            WalkInEntrance(EntranceX, 0f, 3f);

            // ---- Chez came along from Stage 2: he follows from the doorway ----
            var chez = FriendBot(level, "FriendBot_Legs", new Vector3(EntranceX - 0.8f, 0f, 0.6f), 1);
            AddFollower(chez, true);

            Save(scene, ScenePath);
        }
    }
}
