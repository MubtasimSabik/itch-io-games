using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Managers
{
    /// <summary>
    /// Pairs the keyboard to both players on the title screen and remembers it for the rest of the run.
    /// </summary>
    public class DeviceBinder : MonoBehaviour
    {
        public PlayerInput player1;
        public PlayerInput player2;

        private IEnumerator Start()
        {
            // PlayerInput sets up its user on enable; wait a frame so both exist.
            yield return null;

            var selectionManager = PlayerSelectionManager.Instance;
            if (selectionManager == null)
            {
                Debug.LogError("PlayerSelectionManager.Instance is missing!");
                yield break;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Debug.LogWarning("No keyboard available.");
                yield break;
            }

            InputUser.PerformPairingWithDevice(keyboard, player1.user);
            InputUser.PerformPairingWithDevice(keyboard, player2.user);

            selectionManager.player1Selection.Device = keyboard;
            selectionManager.player2Selection.Device = keyboard;
        }
    }
}
