using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Selects a menu item so it always lights up (developer 2026-12-03: with a gamepad the menu showed no highlight
    /// until the mouse touched a button). Unity's EventSystem ignores a request to select what's already selected, so a
    /// button that was selected while its panel was hidden never got a fresh "select" (and its glow had been switched
    /// off with the panel). Clearing first makes the select go through.
    /// </summary>
    public static class MenuSelect
    {
        public static void Select(GameObject target)
        {
            var system = EventSystem.current;
            if (system == null || target == null) return;
            if (system.currentSelectedGameObject == target) system.SetSelectedGameObject(null);
            system.SetSelectedGameObject(target);
        }
    }
}
