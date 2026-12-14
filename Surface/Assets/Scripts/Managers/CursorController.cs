using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Managers
{
    public class CursorController : MonoBehaviour
    {
        public Image cursorImage; // Assign this in the Inspector

        void Awake()
        {
            ForceHideCursor();
        }

        void Update()
        {
            ForceHideCursor();

            if (cursorImage != null && Mouse.current != null)
            {
                Vector2 cursorPos = Mouse.current.position.ReadValue();

                // NaN protection
                if (float.IsNaN(cursorPos.x) || float.IsNaN(cursorPos.y))
                    return;

                cursorPos.x = Mathf.Clamp(cursorPos.x, 0, Screen.width);
                cursorPos.y = Mathf.Clamp(cursorPos.y, 0, Screen.height);

                cursorImage.transform.position = cursorPos;
            }
        }


        private void ForceHideCursor()
        {
            Cursor.visible = false; // Hide Windows cursor
            Cursor.lockState = CursorLockMode.Confined; // Keep cursor inside the game window
            //Debug.Log("Cursor forced to be hidden");
        }
    }
}