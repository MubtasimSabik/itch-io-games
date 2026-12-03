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
            AddControlsButton();
            // Visible pad / keyboard highlight on the volume rows (their own tint didn't show).
            foreach (var slider in new[] { mainVolume, musicVolume, fxVolume })
                if (slider != null && slider.GetComponent<SliderGlow>() == null) slider.gameObject.AddComponent<SliderGlow>();
        }

        // ---------- Controls (developer 2026-12-03: a control map with Keyboard | Gamepad tabs) ----------

        private ControlsOverlay controls;
        private Button controlsButton;

        /// <summary>A CONTROLS button (a copy of Back, placed just above it) that opens the control map.</summary>
        private void AddControlsButton()
        {
            var canvas = GetComponentInParent<Canvas>(true);
            if (canvas == null) return;
            controlsButton = Instantiate(back.gameObject, back.transform.parent).GetComponent<Button>();
            controlsButton.name = "Controls";
            controlsButton.transform.SetSiblingIndex(back.transform.GetSiblingIndex());
            controlsButton.onClick.RemoveAllListeners();
            var label = controlsButton.GetComponentInChildren<Text>(true);
            if (label != null) label.text = "CONTROLS";
            // Without a layout group the copy would sit on Back: lift it one button-height up.
            if (back.transform.parent.GetComponent<LayoutGroup>() == null)
            {
                var brt = (RectTransform)controlsButton.transform;
                brt.anchoredPosition += new Vector2(0f, brt.rect.height + 16f);
            }
            controls = ControlsOverlay.Build(canvas, back);
            controlsButton.onClick.AddListener(() => controls.Open(controlsButton));
            LinkVertically(mainVolume, musicVolume, fxVolume, controlsButton, back);
        }

        /// <summary>
        /// Up / down through the panel in order (developer 2026-12-03: the pad skipped CONTROLS, because the rows had
        /// fixed links FX → Back from the builder). Left / right stay free, so the sliders still change the volume.
        /// </summary>
        private static void LinkVertically(params Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? items[i - 1] : null,
                    selectOnDown = i < items.Length - 1 ? items[i + 1] : null,
                };
                items[i].navigation = nav;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            mainVolume.SetValueWithoutNotify(GameSettings.MainVolume);
            musicVolume.SetValueWithoutNotify(GameSettings.MusicVolume);
            fxVolume.SetValueWithoutNotify(GameSettings.FxVolume);
            Refresh();
            MenuSelect.Select(mainVolume.gameObject);
        }

        public void Close()
        {
            // Back on the control map returns to Options first.
            if (controls != null && controls.IsOpen)
            {
                controls.Close();
                return;
            }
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
