using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Managers
{
    /// <summary>
    /// On the title screen, gives each player a device (see <see cref="PlayerDevices"/>) and remembers it
    /// for the rest of the run. Pads plugged in or out while on the title are picked up straight away.
    /// </summary>
    public class DeviceBinder : MonoBehaviour
    {
        public PlayerInput player1;
        public PlayerInput player2;

        private IEnumerator Start()
        {
            // PlayerInput sets up its user on enable; wait a frame so both exist.
            yield return null;
            Bind();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDestroy()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Joystick && (change == InputDeviceChange.Added || change == InputDeviceChange.Removed))
                Bind();
        }

        private void Bind()
        {
            var selection = PlayerSelectionManager.Instance;
            if (selection == null)
            {
                Debug.LogError("PlayerSelectionManager.Instance is missing!");
                return;
            }

            PlayerDevices.Choose(out var device1, out var device2);
            if (device1 == null)
            {
                Debug.LogWarning("No input devices available.");
                return;
            }

            selection.player1Selection.Device = device1;
            selection.player2Selection.Device = device2;

            PlayerDevices.Pair(player1, device1);
            PlayerDevices.Pair(player2, device2);
        }
    }
}
