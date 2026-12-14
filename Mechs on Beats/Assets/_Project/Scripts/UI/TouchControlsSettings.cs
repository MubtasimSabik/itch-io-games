using UnityEngine;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Tuning for the on-screen gamepad shown on phones and tablets (<see cref="TouchControls"/>). Lives in
    /// Resources/TouchControlsSettings so the controls can load it from any scene. Sizes and offsets are in canvas
    /// pixels at 1920x1080 (the canvas scales with the screen).
    /// </summary>
    [CreateAssetMenu(menuName = "NRB/Touch Controls Settings", fileName = "TouchControlsSettings")]
    public class TouchControlsSettings : ScriptableObject
    {
        [Header("When")]
        [Tooltip("Show them in the editor and on desktop too (to try the layout with the mouse).")]
        public bool showOnDesktop;

        [Header("Look")]
        [Range(0f, 1f)] public float idleOpacity = 0.45f;
        [Range(0f, 1f)] public float pressedOpacity = 0.9f;
        [Tooltip("While a dialogue box is up, everything but A (which advances it) fades to this (×), so the box reads.")]
        [Range(0f, 1f)] public float dialogueFade = 0.2f;
        public Color frameColor = new Color(0f, 0.94f, 1f);
        public Color buttonA = new Color(0.36f, 0.8f, 0.3f);
        public Color buttonB = new Color(0.9f, 0.25f, 0.25f);
        public Color buttonX = new Color(0.25f, 0.55f, 1f);
        public Color buttonY = new Color(1f, 0.82f, 0.2f);

        [Header("Stick (bottom left)")]
        [Tooltip("Centre of the stick from the bottom-left corner.")]
        public Vector2 stickOffset = new Vector2(260f, 250f);
        public float stickBaseSize = 300f;
        public float stickKnobSize = 140f;
        [Tooltip("How far the knob travels for a full push.")]
        public float stickRange = 110f;
        [Tooltip("A thumb landing this far from the stick still grabs it (the stick's centre moves under the thumb).")]
        public float stickGrabRange = 220f;
        [Tooltip("Double-push to run: seconds allowed between the two pushes (a pad's is 0.25).")]
        public float runTapWindow = 0.45f;
        [Tooltip("Double-push to run: below this share of a full push the stick counts as let go, so a flick back to " +
                 "halfway is enough between the pushes (a pad needs it back near the centre). Also the least push that " +
                 "keeps a run going.")]
        [Range(0.2f, 0.9f)] public float runTapLevel = 0.5f;

        [Header("Buttons (bottom right, diamond like a pad: Y top, A bottom, X left, B right)")]
        [Tooltip("Centre of the diamond from the bottom-right corner.")]
        public Vector2 buttonsOffset = new Vector2(270f, 260f);
        public float buttonSize = 150f;
        [Tooltip("Distance from the diamond's centre to each button's centre.")]
        public float buttonSpread = 135f;

        [Header("Pause (top right)")]
        [Tooltip("Centre of the pause button from the top-right corner (below the enemy health bar).")]
        public Vector2 pauseOffset = new Vector2(70f, 170f);
        public float pauseSize = 90f;
    }
}
