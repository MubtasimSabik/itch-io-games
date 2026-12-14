using System.Collections.Generic;
using Rules;
using UnityEngine;
#if !UNITY_WEBGL
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Controllers;
#endif

namespace Managers
{
    /// <summary>
    /// Owns the best-scores table. Saved in PlayerPrefs, which persists on Windows and in the browser.
    /// </summary>
    public class HighscoreManager : MonoBehaviour
    {
        private const string PrefsKey = "best_scores";

        public static HighscoreManager Instance { get; private set; }

        private ScoreTable _table = new();

        public IReadOnlyList<ScoreEntry> Scores => _table.Entries;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Load();
        }

        public void AddScore(string player1Name, string player2Name, float time)
        {
            _table.Add($"{player1Name} / {player2Name}", time);
            Save();
        }

        public float GetTopScore() => _table.Best;

        private void Save()
        {
            PlayerPrefs.SetString(PrefsKey, _table.ToJson());
            PlayerPrefs.Save();
        }

        private void Load()
        {
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                _table = ScoreTable.FromJson(PlayerPrefs.GetString(PrefsKey));
                return;
            }

#if !UNITY_WEBGL
            if (ImportOldSaveFile(_table))
                Save();
#endif
        }

#if !UNITY_WEBGL
        /// <summary>
        /// Versions up to 2.4 saved scores to highscores.dat with BinaryFormatter.
        /// Read it once so existing scores carry over; the file itself is left alone.
        /// </summary>
        private static bool ImportOldSaveFile(ScoreTable table)
        {
            var path = Path.Combine(Application.persistentDataPath, "highscores.dat");
            if (!File.Exists(path)) return false;

            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
#pragma warning disable SYSLIB0011, CS0618
                var old = new BinaryFormatter().Deserialize(stream) as List<HighscoreEntry>;
#pragma warning restore SYSLIB0011, CS0618
                if (old == null) return false;

                foreach (var entry in old)
                    table.Add(entry.name, entry.time);
                return old.Count > 0;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Could not import old scores: " + e.Message);
                return false;
            }
        }
#endif
    }
}
