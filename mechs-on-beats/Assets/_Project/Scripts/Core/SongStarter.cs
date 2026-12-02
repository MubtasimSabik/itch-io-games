using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Browsers block audio until a user gesture, so the song waits for the first key, click or pad button.
    /// Doing the same on desktop keeps both builds behaving identically.
    /// </summary>
    public class SongStarter : MonoBehaviour
    {
        [SerializeField] private BeatClock beatClock;
        [SerializeField] private string prompt = "PRESS ANY KEY";

        private GUIStyle style;

        /// <summary>
        /// Set by the main menu: the player already clicked/pressed something on this page (which unlocks browser
        /// audio), so the song starts as soon as the level loads instead of asking for a key.
        /// </summary>
        public static bool GestureAlreadyHappened;

        private void Reset()
        {
            beatClock = GetComponent<BeatClock>();
        }

        private void Update()
        {
            if (beatClock == null || beatClock.IsPlaying || GamePause.IsPaused) return;
            if (GestureAlreadyHappened || AnyInputThisFrame()) beatClock.StartSong();
        }

        private static bool AnyInputThisFrame()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;

            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;

            var pad = Gamepad.current;
            if (pad != null)
            {
                // Gamepad has no anyKey; the face buttons and start cover how players actually press "go".
                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                    pad.startButton.wasPressedThisFrame) return true;
            }
            return false;
        }

        // Temporary prompt until the real title UI exists.
        private void OnGUI()
        {
            if (beatClock == null || beatClock.IsPlaying || GamePause.IsPaused || GestureAlreadyHappened) return;
            if (UI.TitleCard.AnyShowing) return; // after the chapter title
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(Screen.height * 0.05f),
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };
                style.normal.textColor = new Color(0f, 0.94f, 1f);
            }
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), prompt, style);
        }
    }
}
