using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Master volume via AudioListener.volume, saved in PlayerPrefs. Slider top-right plus
    /// - / = keys. Temporary IMGUI until the real options UI exists.
    /// </summary>
    public class VolumeControl : MonoBehaviour
    {
        private const string VolumeKey = "NRB.MasterVolume";

        [SerializeField, Range(0f, 1f)] private float defaultVolume = 0.5f;
        [SerializeField] private float keyStep = 0.1f;

        private float volume;
        private GUIStyle label;

        private void Awake()
        {
            volume = PlayerPrefs.GetFloat(VolumeKey, defaultVolume);
            AudioListener.volume = volume;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) SetVolume(volume - keyStep);
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) SetVolume(volume + keyStep);
        }

        private void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumeKey, volume);
        }

        private void OnDisable()
        {
            PlayerPrefs.Save();
        }

        private void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight };
                label.normal.textColor = Color.white;
            }

            const float w = 220f;
            // Bottom-right: the top-right corner belongs to the enemy health bar.
            float x = Screen.width - w - 10f;
            float y = Screen.height - 34f;
            GUI.Label(new Rect(x, y, 70, 20), $"VOL {Mathf.RoundToInt(volume * 100)}", label);
            float v = GUI.HorizontalSlider(new Rect(x + 80, y + 5f, w - 80, 20), volume, 0f, 1f);
            if (!Mathf.Approximately(v, volume)) SetVolume(v);
        }
    }
}
