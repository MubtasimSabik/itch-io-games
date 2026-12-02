using System;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Gauntlet mode's waves (developer design 2026-12-03): rounds of grunt waves ending in a boss wave. Each round has
    /// its own music and platform layout (GauntletDirector switches them). Edit the numbers here; the director reads them.
    /// </summary>
    [CreateAssetMenu(menuName = "NRB/Gauntlet Run", fileName = "GauntletRun")]
    public class GauntletRun : ScriptableObject
    {
        [Serializable]
        public class Group
        {
            public GameObject prefab;
            [Min(1)] public int count = 1;
        }

        [Serializable]
        public class Wave
        {
            [Tooltip("A boss wave (the round's last): shows BOSS instead of the wave number.")]
            public bool boss;
            [Tooltip("Spawned in this order (the boss first on a boss wave).")]
            public Group[] enemies = new Group[0];

            public int Total
            {
                get
                {
                    int n = 0;
                    foreach (var g in enemies) if (g != null && g.prefab != null) n += g.count;
                    return n;
                }
            }
        }

        [Serializable]
        public class Round
        {
            [Tooltip("The round's track (its BeatMap); empty keeps the music playing.")]
            public BeatMap music;
            public Wave[] waves = new Wave[0];
        }

        [SerializeField] private Round[] rounds = new Round[0];

        public Round[] Rounds => rounds;

        /// <summary>The wave number (1-based, across rounds) of round <paramref name="round"/>'s first wave.</summary>
        public int FirstWaveNumber(int round)
        {
            int n = 1;
            for (int r = 0; r < round && r < rounds.Length; r++) n += rounds[r].waves.Length;
            return n;
        }

#if UNITY_EDITOR
        public void EditorSetRounds(Round[] value) => rounds = value;
#endif
    }
}
