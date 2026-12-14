using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Managers
{
    public class DeviceBinder : MonoBehaviour
    {
        public PlayerInput player1;
        public PlayerInput player2;

        void Start()
        {
            StartCoroutine(BindDevicesNextFrame());
        }

        IEnumerator BindDevicesNextFrame()
        {
            yield return null;

            // var gamepadLike = InputSystem.devices
            //     .Where(d => d is Joystick && d.displayName.Contains("USB gamepad"))
            //     .ToList();

            var keyboard = Keyboard.current;

            var selectionManager = PlayerSelectionManager.Instance;
            if (selectionManager == null)
            {
                Debug.LogError("PlayerSelectionManager.Instance is missing!");
                yield break;
            }
            
            if (keyboard != null)
            {
                InputUser.PerformPairingWithDevice(keyboard, player1.user);
                InputUser.PerformPairingWithDevice(keyboard, player2.user);

                //player1.SwitchCurrentControlScheme("Keyboard", keyboard);
                //player2.SwitchCurrentControlScheme("Keyboard", keyboard);

                selectionManager.player1Selection.Device = keyboard;
                selectionManager.player2Selection.Device = keyboard;

                //Debug.Log("Keyboard paired to both players.");
            }

            // else if (gamepadLike.Count == 2)
            // {
            //     var p1Device = gamepadLike[0];
            //     var p2Device = gamepadLike[1];
            //
            //     InputUser.PerformPairingWithDevice(p1Device, player1.user);
            //     player1.SwitchCurrentControlScheme("Gamepad", p1Device);
            //
            //     InputUser.PerformPairingWithDevice(p2Device, player2.user);
            //     player2.SwitchCurrentControlScheme("Gamepad", p2Device);
            //
            //     selectionManager.player1Selection.Device = p1Device;
            //     selectionManager.player2Selection.Device = p2Device;
            //
            //     //Debug.Log("Gamepads paired to Player 1 and Player 2");
            // }
            //
            // else if (gamepadLike.Count == 1 && keyboard != null)
            // {
            //     var p1Device = gamepadLike[0];
            //
            //     InputUser.PerformPairingWithDevice(p1Device, player1.user);
            //     player1.SwitchCurrentControlScheme("Gamepad", p1Device);
            //
            //     InputUser.PerformPairingWithDevice(keyboard, player2.user);
            //     player2.SwitchCurrentControlScheme("Keyboard", keyboard);
            //
            //     selectionManager.player1Selection.Device = p1Device;
            //     selectionManager.player2Selection.Device = keyboard;
            //
            //     //Debug.Log("Gamepad paired to Player 1 | Keyboard paired to Player 2");
            // }
            else
            {
                Debug.LogWarning("No input devices available.");
            }
        }
    }
}


