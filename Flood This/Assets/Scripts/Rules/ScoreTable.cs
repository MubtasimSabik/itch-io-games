using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rules
{
    [Serializable]
    public struct ScoreEntry
    {
        public string name;
        public float time;
    }

    /// <summary>
    /// The best-scores list: longest survival first, capped at <see cref="MaxEntries"/>.
    /// Saved as JSON so it works the same in Windows and browser builds.
    /// </summary>
    [Serializable]
    public class ScoreTable
    {
        public const int MaxEntries = 15;

        [SerializeField] private List<ScoreEntry> entries = new();

        public IReadOnlyList<ScoreEntry> Entries => entries;

        public float Best => entries.Count == 0 ? 0f : entries[0].time;

        /// <summary>Inserts a score in order. On a tie the older score stays ahead.</summary>
        public void Add(string name, float time)
        {
            var index = 0;
            while (index < entries.Count && entries[index].time >= time)
                index++;

            if (index >= MaxEntries) return;

            entries.Insert(index, new ScoreEntry { name = name, time = time });
            if (entries.Count > MaxEntries)
                entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Reads a saved table. Missing or unreadable data gives an empty table.</summary>
        public static ScoreTable FromJson(string json)
        {
            var result = new ScoreTable();
            if (string.IsNullOrEmpty(json)) return result;

            ScoreTable loaded;
            try
            {
                loaded = JsonUtility.FromJson<ScoreTable>(json);
            }
            catch (ArgumentException)
            {
                return result;
            }

            if (loaded?.entries == null) return result;

            // Re-adding keeps the order and the cap correct even if the saved data was edited by hand.
            foreach (var entry in loaded.entries)
                result.Add(entry.name, entry.time);
            return result;
        }
    }
}
