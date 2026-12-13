using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// The one place game-wide (static) state is reset. Two lifetimes:
    /// <list type="bullet">
    /// <item><b>Per scene</b>, reset here every time a scene replaces the last one (before the new scene's Start, so a
    /// scene's own setup can still change them): <see cref="StoryLock"/> (a cutscene's hold on the enemies),
    /// <c>Combat.BeatBonus.Enabled</c> (on-beat judging; only the tutorial turns it off, until its beat lesson) and
    /// <see cref="DialogueSignal"/> (a dialogue box on screen).</item>
    /// <item><b>Per session</b>, kept across scene loads on purpose and reset only when the game (or Play mode)
    /// starts, each next to its owner: <c>Level.StageDirector</c> retry/title-skip (a stage reloaded after a death),
    /// <c>Level.SceneTransition</c> (the held preload), <see cref="GamePause"/> (cleared by the pause menu when it
    /// leaves), <c>UI.ControlGlyphs</c> (last device used), <c>UI.MainMenu</c> (startup notice shown),
    /// <see cref="DebugOverlay"/>, and <c>FX.TelegraphIndicator</c>'s shared material.</item>
    /// </list>
    /// New global state should pick one of the two and be listed here.
    /// </summary>
    public static class GameSession
    {
        // SubsystemRegistration also runs when Play mode starts without a domain reload, so unhook first.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return; // an additive load joins the current scene
            ResetSceneState();
        }

        /// <summary>Per-scene state back to its defaults (see the class notes).</summary>
        public static void ResetSceneState()
        {
            // A scene change mid-cutscene (the tutorial's ending drops into Stage 1 still locked) must not leave it held.
            StoryLock.Reset();
            Combat.BeatBonus.Enabled = true;
            DialogueSignal.OnScreen = false;
        }
    }
}
