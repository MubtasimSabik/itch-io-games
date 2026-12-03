using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>Draws the owner's current FSM state above its head while the F1 overlay is on.</summary>
    public class FsmDebugLabel : MonoBehaviour
    {
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.3f, 0f);

        private IDebugStateSource source;
        private GUIStyle style;

        private void Awake()
        {
            // Release builds have no debug overlay: switched off, so Unity never calls its OnGUI (one per character).
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            source = GetComponent<IDebugStateSource>();
        }

        private void OnGUI()
        {
            if (!DebugOverlay.Visible || source == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + worldOffset);
            if (screen.z < 0f) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
            }
            GUI.Label(new Rect(screen.x - 80f, Screen.height - screen.y - 12f, 160f, 24f), source.DebugStateName, style);
        }
    }
}
