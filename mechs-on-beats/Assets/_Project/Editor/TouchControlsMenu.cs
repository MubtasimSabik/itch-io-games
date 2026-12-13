using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// The on-screen gamepad is built at runtime (<see cref="TouchControls"/>); this makes its settings asset once
    /// (Resources/TouchControlsSettings) and selects it for tuning. Tick Show On Desktop to try the layout in the
    /// editor with the mouse.
    /// </summary>
    public static class TouchControlsMenu
    {
        private const string Folder = "Assets/_Project/Resources";
        private const string Path = Folder + "/TouchControlsSettings.asset";

        [MenuItem("NRB/Touch Controls/Settings")]
        public static void SelectSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TouchControlsSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<TouchControlsSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
                Debug.Log("[TouchControls] Created " + Path);
            }
            Selection.activeObject = settings;
        }
    }
}
