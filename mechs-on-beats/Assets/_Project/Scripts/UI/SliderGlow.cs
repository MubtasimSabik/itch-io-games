using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Highlight for an Options volume row (developer 2026-12-03: with a gamepad the Options menu showed no highlight at
    /// all; the sliders' own tint was invisible). When the slider is selected (pad / keyboard) or hovered, a lit plate
    /// appears behind its row and the row's label turns white, matching the NeonButton glow. Added at runtime by
    /// OptionsPanel, so the menu scene and pause prefab stay untouched. Unscaled time: menus run while paused.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class SliderGlow : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private static readonly Color PlateLit = new Color(0.07f, 0.27f, 0.36f, 0.85f);
        private static readonly Color Accent = new Color(1f, 0.17f, 0.84f);

        private Image plate;
        private Outline plateBorder;
        private Text label;
        private Color labelColor;
        private bool lit;
        private float amount;

        private void Awake()
        {
            var row = transform.parent as RectTransform;
            if (row == null) return;
            label = row.Find("Label") != null ? row.Find("Label").GetComponent<Text>() : null;
            if (label != null) labelColor = label.color;

            // A plate behind the whole row, drawn first so the row sits on top of it.
            var go = new GameObject("Glow", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(row, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-16f, -8f);
            rt.offsetMax = new Vector2(16f, 8f);
            plate = go.AddComponent<Image>();
            plate.raycastTarget = false;
            plateBorder = go.AddComponent<Outline>();
            plateBorder.effectDistance = new Vector2(2f, 2f);
            Apply(0f);
        }

        private void OnEnable()
        {
            // Already the selection when the panel reappears: light up without waiting for a new select.
            lit = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        }

        private void OnDisable()
        {
            lit = false;
            amount = 0f;
            Apply(0f);
        }

        public void OnSelect(BaseEventData eventData) => lit = true;
        public void OnDeselect(BaseEventData eventData) => lit = false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        private void Update()
        {
            float target = lit ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, 14f * Time.unscaledDeltaTime);
            Apply(amount);
        }

        private void Apply(float t)
        {
            if (plate != null) plate.color = new Color(PlateLit.r, PlateLit.g, PlateLit.b, PlateLit.a * t);
            if (plateBorder != null) plateBorder.effectColor = new Color(Accent.r, Accent.g, Accent.b, t);
            if (label != null) label.color = Color.Lerp(labelColor, Color.white, t);
        }
    }
}
