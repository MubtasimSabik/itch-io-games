using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>Saved progression. Gauntlet mode unlocks once Story mode has been finished.</summary>
    public static class GameProgress
    {
        private const string StoryKey = "NRB.StoryCompleted";

        public static bool StoryCompleted => PlayerPrefs.GetInt(StoryKey, 0) == 1;
        public static bool GauntletUnlocked => StoryCompleted;

        /// <summary>Call when the last story section is cleared.</summary>
        public static void MarkStoryCompleted()
        {
            PlayerPrefs.SetInt(StoryKey, 1);
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("NRB/Progress/Unlock Gauntlet (finish story)")]
        private static void EditorUnlock() => MarkStoryCompleted();

        [UnityEditor.MenuItem("NRB/Progress/Reset Progress")]
        private static void EditorReset()
        {
            PlayerPrefs.DeleteKey(StoryKey);
            PlayerPrefs.Save();
        }
#endif
    }
}
