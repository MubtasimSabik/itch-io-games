using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using Controllers;
using UnityEngine;

namespace Managers
{
    public class HighscoreManager : MonoBehaviour
    {
        public static HighscoreManager Instance { get; private set; }

        private string _savePath;
        private const int MaxScores = 15;

        public List<HighscoreEntry> scores = new();

// #if UNITY_EDITOR || DEVELOPMENT_BUILD
//         private void Update()
//         {
//             if (Keyboard.current == null) return;
//
//             // Press Ctrl + Alt + Shift + Backspace to wipe scores
//             if (Keyboard.current.leftCtrlKey.isPressed &&
//                 Keyboard.current.leftAltKey.isPressed &&
//                 Keyboard.current.leftShiftKey.isPressed &&
//                 Keyboard.current.backspaceKey.wasPressedThisFrame)
//             {
//                 ClearAllScores();
//             }
//         }
// #endif

    
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _savePath = Path.Combine(Application.persistentDataPath, "highscores.dat");
            LoadScores();
        }

        public void AddScore(string player1Name, string player2Name, float time)
        {
            var combined = $"{player1Name} / {player2Name}";
            scores.Add(new HighscoreEntry { name = combined, time = time });

            scores = scores
                .OrderByDescending(s => s.time)
                .Take(MaxScores)
                .ToList();

            SaveScores();
        }

        public void SaveScores()
        {
            try
            {
                using FileStream fs = new(_savePath, FileMode.Create);
                BinaryFormatter formatter = new();
                formatter.Serialize(fs, scores);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Failed to save scores: " + e);
            }
        }
    
        public float GetTopScore()
        {
            if (scores.Count == 0)
                return 0f;

            //scores.Sort((a, b) => b.time.CompareTo(a.time)); // Ensure highest first
            return scores[0].time;
        }


        public void LoadScores()
        {
            if (!File.Exists(_savePath)) return;

            try
            {
                using FileStream fs = new(_savePath, FileMode.Open);
                BinaryFormatter formatter = new();
                scores = formatter.Deserialize(fs) as List<HighscoreEntry> ?? new();
            }
            catch (System.Exception e)
            {
                Debug.LogError("Failed to load scores: " + e);
            }
        }
    
        // public void ClearAllScores()
        // {
        //     scores.Clear();
        //
        //     string savePath = Path.Combine(Application.persistentDataPath, "highscores.dat");
        //     if (File.Exists(savePath))
        //         File.Delete(savePath);
        //
        //     Debug.Log("All high scores cleared.");
        // }

    }
}