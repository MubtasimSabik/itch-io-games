using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Neon look for a menu button: dark plate with a thin neon border; when selected (keyboard/pad) or hovered it
    /// lights up, the border switches to the accent colour, the label turns white and it pops slightly. Hovering
    /// selects, so mouse and keyboard/pad share one highlight. Unscaled time: menus run while the game is paused.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class NeonButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private Image plate;
        [SerializeField] private Outline border;
        [SerializeField] private Text label;
        [SerializeField] private Color plateColor = new Color(0.08f, 0.07f, 0.18f, 1f);
        [SerializeField] private Color plateLit = new Color(0.07f, 0.27f, 0.36f, 1f);
        [SerializeField] private Color neon = new Color(0f, 0.94f, 1f);
        [SerializeField] private Color accent = new Color(1f, 0.17f, 0.84f);
        [SerializeField] private Color disabledColor = new Color(0.35f, 0.35f, 0.45f);
        [SerializeField] private float litScale = 1.06f;
        [SerializeField] private float speed = 14f;

        private Button button;
        private bool lit;
        private float amount;

        private void Awake()
        {
            button = GetComponent<Button>();
            Apply(0f);
        }

        private void OnEnable()
        {
            // Already the selection when its panel reappears: light up without waiting for a new select.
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
            if (button.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        private void Update()
        {
            float target = lit && button.interactable ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, speed * Time.unscaledDeltaTime);
            Apply(amount);
        }

        private void Apply(float t)
        {
            bool on = button == null || button.interactable;
            if (plate != null) plate.color = Color.Lerp(plateColor, plateLit, t);
            if (border != null) border.effectColor = on ? Color.Lerp(neon, accent, t) : disabledColor * 0.6f;
            if (label != null) label.color = on ? Color.Lerp(neon, Color.white, t) : disabledColor;
            transform.localScale = Vector3.one * Mathf.Lerp(1f, litScale, t);
        }

        /// <summary>Refresh colours after interactable changes (e.g. a locked mode).</summary>
        public void Refresh() => Apply(amount);
    }
}
