using System;

namespace Controllers
{
    /// <summary>Row format of the old highscores.dat save, kept only to import it.</summary>
    [Serializable]
    public class HighscoreEntry
    {
        public string name;
        public float time; 
    }
}