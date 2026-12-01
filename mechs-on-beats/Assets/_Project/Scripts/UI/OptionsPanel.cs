using System;
using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>Options: Main volume (0 mutes everything), Music, FX (both 20–100%), Back. Shared by both menus.</summary>
    public class OptionsPanel : MonoBehaviour
    {
        [SerializeField] private Slider mainVolume;
        [SerializeField] private Slider musicVolume;
        [SerializeField] private Slider fxVolume;
        [SerializeField] private Text mainValue;
        [SerializeField] private Text musicValue;
        [SerializeField] private Text fxValue;
        [SerializeField] private Button back;

        /// <summary>Raised when Back is pressed (or cancel); the owning menu shows its previous panel.</summary>
        public event Action Closed;

        private void Awake()
        {
            mainVolume.onValueChanged.AddListener(v => { GameSettings.SetMainVolume(v); Refresh(); });
            // Music and FX bars span the full 0–100% track but stop at the 20% floor: dragging lower holds the
            // handle there.
            musicVolume.onValueChanged.AddListener(v => { GameSettings.SetMusicVolume(Floor(musicVolume, v)); Refresh(); });
            fxVolume.onValueChanged.AddListener(v => { GameSettings.SetFxVolume(Floor(fxVolume, v)); Refresh(); });
            back.onClick.AddListener(Close);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            mainVolume.SetValueWithoutNotify(GameSettings.MainVolume);
            musicVolume.SetValueWithoutNotify(GameSettings.MusicVolume);
            fxVolume.SetValueWithoutNotify(GameSettings.FxVolume);
            Refresh();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(mainVolume.gameObject);
        }

        public void Close()
        {
            GameSettings.Save();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private static float Floor(Slider slider, float value)
        {
            if (value >= GameSettings.MinMixVolume) return value;
            slider.SetValueWithoutNotify(GameSettings.MinMixVolume);
            return GameSettings.MinMixVolume;
        }

        private void Refresh()
        {
            mainValue.text = Mathf.RoundToInt(GameSettings.MainVolume * 100f) + "%";
            musicValue.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";
            fxValue.text = Mathf.RoundToInt(GameSettings.FxVolume * 100f) + "%";
        }
    }
}
