using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Managers
{
    /// <summary>
    /// The one place the game reads player input from. Every script uses these actions instead of
    /// UnityEngine.Input or its own GameControls, so keyboard and gamepad bindings live only in
    /// GameControls.inputactions. The actions stay enabled for the whole run, pause menu included.
    /// Also tracks whether the player last used a gamepad, so prompts can show the right buttons.
    /// </summary>
    public static class GameInput
    {
        private static GameControls _controls;

        public static GameControls.PlayerActions Player
        {
            get
            {
                if (_controls == null)
                {
                    _controls = new GameControls();
                    _controls.Player.Get().actionTriggered += OnActionTriggered;
                    _controls.Enable();
                }
                return _controls.Player;
            }
        }

        /// <summary>-1 (left) to 1 (right); analog on a stick.</summary>
        public static float MoveX => Player.Move.ReadValue<Vector2>().x;

        /// <summary>-1 (down) to 1 (up); analog on a stick.</summary>
        public static float MoveY => Player.Move.ReadValue<Vector2>().y;

        /// <summary>True when the last input came from a gamepad.</summary>
        public static bool UsingGamepad { get; private set; }

        /// <summary>Raised when the player switches between keyboard and gamepad.</summary>
        public static event Action DeviceChanged;

        private static void OnActionTriggered(InputAction.CallbackContext context)
        {
            if (context.control == null) return;
            var gamepad = context.control.device is Gamepad;
            if (gamepad == UsingGamepad) return;
            UsingGamepad = gamepad;
            DeviceChanged?.Invoke();
        }

        // With domain reload turned off in the editor, statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            _controls?.Dispose();
            _controls = null;
            UsingGamepad = false;
            DeviceChanged = null;
        }
    }
}
