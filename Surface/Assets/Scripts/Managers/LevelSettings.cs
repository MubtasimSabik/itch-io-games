using UnityEngine;

namespace Managers
{
    /// <summary>
    /// Per-scene settings, placed once in every scene: the music that plays there and, for playable levels,
    /// how many of each barrier the player gets. SceneController and AudioManager read it when the scene loads,
    /// so levels can be renamed or reordered without touching code.
    /// </summary>
    public class LevelSettings : MonoBehaviour
    {
        [Tooltip("Music for this scene. Empty keeps whatever is already playing.")]
        public AudioClip music;

        [Header("Barriers")]
        [Tooltip("Off for menus and story scenes: no barrier UI.")]
        public bool usesBarriers = true;
        public int basicBarriers;
        public int bounceBarriers;
        public int reflectBarriers;

        /// <summary>The settings of the scene that just loaded, if it has any.</summary>
        public static LevelSettings Current => FindFirstObjectByType<LevelSettings>();
    }
}
