using UnityEditor;
using UnityEngine;
using static NeonRhythmBrawl.Editor.StageBuildKit;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Builds Scenes/Stage3.unity as a PLACEHOLDER (developer, 2026-12-02: "set up the transition to Stage 3, we'll
    /// design it later"): so Stage 2's door leads somewhere. Kruft walks in through a door with Chez following, onto one
    /// plain roof with the skyline, a title card, music and the systems every stage needs. No fights yet, so the
    /// exit door (to Stage 4) stays shut. Replace the layout section when Stage 3 is designed (docs/levels/stage3.md).
    /// Created ONCE: "NRB/Build Stage 3 Scene" refuses to overwrite it; the "(overwrite)" item does.
    /// </summary>
    public static class Stage3SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Stage3.unity";
        /// <summary>Placeholder title until the stage is designed and named.</summary>
        public const string Title = "STAGE 3";
        private const string MusicPath = "Assets/_Project/Audio/Music/background_1.mp3";
        private const string BeatMapPath = "Assets/_Project/Data/Audio/BeatMaps/background_1_BeatMap.asset";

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

            // ---- Placeholder layout: one roof ----
            var structure = Group("Structure", level);
            Solid("Wall_Left", structure, MinX - 1f, MinX, -40f, 18f);
            Solid("Wall_Right", structure, MaxX, MaxX + 1f, -40f, 18f);
            Building("Roof", structure, MinX, MaxX, 0f, -40f);

            var backdrop = Group("Backdrop", level);
            Rails(backdrop, MinX, MaxX, 0f);
            var skyline = SkylineBuilder.Build(new Vector3(28f, 12f, 100f), new Vector2(200f, 36f));
            skyline.transform.SetParent(backdrop, true);
            var props = Group("Props", level);
            Lamp(props, 12f, 0f, LampPink);
            Lamp(props, 36f, 0f, LampPink);
            Prop("AC_Stacked", props, new Vector3(24f, 0f, 2.3f), new Vector3(0f, 180f, 0f));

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
