using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Fullscreen on/off: a small button bottom-right (above the volume slider) plus the F key.
    /// Temporary IMGUI until the real options UI exists. On the web, browsers only allow fullscreen from a
    /// user gesture; Unity's web player applies the request on the click/keypress that set it.
    /// </summary>
    public class FullscreenToggle : MonoBehaviour
    {
        private GUIStyle button;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame) Toggle();
        }

        private static void Toggle() => Screen.fullScreen = !Screen.fullScreen;

        private void OnGUI()
        {
            if (button == null) button = new GUIStyle(GUI.skin.button) { fontSize = 14 };

            const float w = 150f;
            var rect = new Rect(Screen.width - w - 10f, Screen.height - 66f, w, 26f);
            if (GUI.Button(rect, Screen.fullScreen ? "EXIT FULLSCREEN (F)" : "FULLSCREEN (F)", button)) Toggle();
        }
    }
}
