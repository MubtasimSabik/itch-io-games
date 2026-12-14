using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Managers
{
    /// <summary>
    /// The game draws its own cursor image; this hides the system cursor and moves the image to the mouse.
    /// It is the only script that sets the cursor state. On desktop the cursor is kept inside the window;
    /// browsers don't support that (and locking needs a click and shows a banner), so on the web it is free.
    /// </summary>
    public class CursorController : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const CursorLockMode LockMode = CursorLockMode.None;
#else
        const CursorLockMode LockMode = CursorLockMode.Confined;
#endif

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


        // Checked every frame so the cursor is hidden again after alt-tabbing; only written when it changed.
        private void ForceHideCursor()
        {
            if (Cursor.visible) Cursor.visible = false;
            if (Cursor.lockState != LockMode) Cursor.lockState = LockMode;
        }
    }
}