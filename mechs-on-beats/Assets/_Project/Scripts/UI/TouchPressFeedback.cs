using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Brightens an on-screen control while a finger is on it. Sits next to the Input System's OnScreenButton /
    /// OnScreenStick on the same object (both get the pointer events).
    /// </summary>
    public class TouchPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Graphic[] graphics;
        private float idleAlpha, pressedAlpha;

        public void Init(float idle, float pressed, params Graphic[] targets)
        {
            idleAlpha = idle;
            pressedAlpha = pressed;
            graphics = targets;
            SetAlpha(idleAlpha);
        }

        public void OnPointerDown(PointerEventData eventData) => SetAlpha(pressedAlpha);
        public void OnPointerUp(PointerEventData eventData) => SetAlpha(idleAlpha);
        private void OnDisable() => SetAlpha(idleAlpha);

        private void SetAlpha(float alpha)
        {
            if (graphics == null) return;
            foreach (var g in graphics)
            {
                if (g == null) continue;
                var c = g.color;
                c.a = alpha;
                g.color = c;
            }
        }
    }
}
