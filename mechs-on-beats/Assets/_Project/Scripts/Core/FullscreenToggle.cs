using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// F toggles fullscreen. No on-screen button: on itch.io the page's own fullscreen button does that job.
    /// Browsers only allow fullscreen from a user gesture; Unity's web player applies the request on the
    /// keypress that set it.
    /// </summary>
    public class FullscreenToggle : MonoBehaviour
    {
        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame) Screen.fullScreen = !Screen.fullScreen;
        }
    }
}
