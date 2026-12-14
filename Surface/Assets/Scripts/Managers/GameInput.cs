using UnityEngine;

namespace Managers
{
    /// <summary>
    /// The one place the game reads player input from. Every script uses these actions instead of
    /// UnityEngine.Input or its own GameControls, so keyboard and gamepad bindings live only in
    /// GameControls.inputactions. The actions stay enabled for the whole run, pause menu included.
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
                    _controls.Enable();
                }
                return _controls.Player;
            }
        }

        /// <summary>-1 (left) to 1 (right).</summary>
        public static float MoveX => Player.Right.ReadValue<float>() - Player.Left.ReadValue<float>();

        /// <summary>-1 (down) to 1 (up).</summary>
        public static float MoveY => Player.Up.ReadValue<float>() - Player.Down.ReadValue<float>();

        // With domain reload turned off in the editor, statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            _controls?.Dispose();
            _controls = null;
        }
    }
}
