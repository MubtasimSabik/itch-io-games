using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Starts the level's song. Browsers block audio until a user gesture; the main menu click provides it
    /// (<see cref="GestureAlreadyHappened"/>), so levels start their music right away. Only a web build opened
    /// straight on a level waits, silently, for the first key or button (the old "PRESS ANY KEY" prompt was
    /// removed). Desktop and the editor never wait.
    /// </summary>
    public class SongStarter : MonoBehaviour
    {
        [SerializeField] private BeatClock beatClock;

        /// <summary>
        /// Set by the main menu: the player already clicked/pressed something on this page (which unlocks browser
        /// audio), so the song starts as soon as the level loads.
        /// </summary>
        public static bool GestureAlreadyHappened;

#if UNITY_WEBGL && !UNITY_EDITOR
        private const bool NeedsGesture = true;
#else
        private const bool NeedsGesture = false;
#endif

        private void Reset()
        {
            beatClock = GetComponent<BeatClock>();
        }

        private void Update()
        {
            if (beatClock == null || beatClock.IsPlaying || GamePause.IsPaused) return;
            if (!NeedsGesture || GestureAlreadyHappened || AnyInputThisFrame()) beatClock.StartSong();
        }

        /// <summary>Any key, mouse button, screen touch, or a pad's face/start button pressed this frame.</summary>
        public static bool AnyInputThisFrame()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;

            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;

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
    }
}
