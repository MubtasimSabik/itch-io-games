using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>Saved progression. Gauntlet mode unlocks once Story mode has been finished.</summary>
    public static class GameProgress
    {
        private const string StoryKey = "NRB.StoryCompleted";

        public static bool StoryCompleted => PlayerPrefs.GetInt(StoryKey, 0) == 1;
        public static bool GauntletUnlocked => StoryCompleted;

        private const string GauntletBestKey = "NRB.GauntletBestWave";
        private const string StorySceneKey = "NRB.StoryScene";

        /// <summary>The story stage to continue from (empty = no story in progress). Saved as each stage starts.</summary>
        public static string SavedStoryScene => PlayerPrefs.GetString(StorySceneKey, "");

        public static void SaveStoryScene(string scene)
        {
            if (string.IsNullOrEmpty(scene) || scene == SavedStoryScene) return;
            PlayerPrefs.SetString(StorySceneKey, scene);
            PlayerPrefs.Save();
        }

        public static void ClearStoryScene()
        {
            PlayerPrefs.DeleteKey(StorySceneKey);
            PlayerPrefs.Save();
        }

        /// <summary>The highest Gauntlet wave reached (0 = never played).</summary>
        public static int BestGauntletWave => PlayerPrefs.GetInt(GauntletBestKey, 0);

        /// <summary>Saves <paramref name="wave"/> if it beats the best.</summary>
        public static void RecordGauntletWave(int wave)
        {
            if (wave <= BestGauntletWave) return;
            PlayerPrefs.SetInt(GauntletBestKey, wave);
            PlayerPrefs.Save();
        }

        /// <summary>Call when the last story section is cleared.</summary>
        public static void MarkStoryCompleted()
        {
            PlayerPrefs.SetInt(StoryKey, 1);
            PlayerPrefs.DeleteKey(StorySceneKey); // finished: nothing to continue
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("NRB/Progress/Unlock Gauntlet (finish story)")]
        private static void EditorUnlock() => MarkStoryCompleted();

        [UnityEditor.MenuItem("NRB/Progress/Reset Progress")]
        private static void EditorReset()
        {
            PlayerPrefs.DeleteKey(StoryKey);
            PlayerPrefs.DeleteKey(GauntletBestKey);
            PlayerPrefs.DeleteKey(StorySceneKey);
            PlayerPrefs.Save();
        }
#endif
    }
}
