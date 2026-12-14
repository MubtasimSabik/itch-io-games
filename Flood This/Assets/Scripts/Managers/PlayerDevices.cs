using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Managers
{
    /// <summary>
    /// Decides which device each player uses and pairs it to their input.
    /// USB joysticks (the NES-style pads the game was built for) take priority over the keyboard:
    /// two pads give each player one, one pad goes to Player 1 and Player 2 keeps the arrow keys,
    /// no pads means both players share the keyboard.
    /// </summary>
    public static class PlayerDevices
    {
        public static void Choose(out InputDevice player1, out InputDevice player2)
        {
            var pads = new List<InputDevice>();
            foreach (var device in InputSystem.devices)
                if (device is Joystick && device.added)
                    pads.Add(device);

            var keyboard = Keyboard.current;
            player1 = pads.Count > 0 ? pads[0] : keyboard;
            player2 = pads.Count > 1 ? pads[1] : keyboard;
        }

        /// <summary>Limits a player's input to one device. Does nothing if either is missing.</summary>
        public static void Pair(PlayerInput input, InputDevice device)
        {
            if (input == null || device == null || !input.user.valid) return;

            input.user.UnpairDevices();
            InputUser.PerformPairingWithDevice(device, input.user);
        }
    }
}
