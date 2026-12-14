using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Single source of truth for one attack. Frame counts are gameplay frames at 60 fps.
    /// NRB/Sync Attack Events writes HitboxOn/HitboxOff/ComboWindowOpen into the clip from these numbers,
    /// and NRB/Build Animators sets the state speed so the clip spans exactly TotalSeconds.
    /// </summary>
    [CreateAssetMenu(menuName = "NRB/Attack Data", fileName = "Attack")]
    public class AttackData : ScriptableObject
    {
        public const float FramesPerSecond = 60f;

        [Tooltip("Animator state that plays this attack (see AnimatorBuilder).")]
        [SerializeField] private string animatorState = "Attack1";
        [Tooltip("Off for attacks timed in code (e.g. the dive stomp, which lasts until it lands). " +
                 "Sync Attack Events and the animator state speed then ignore this attack.")]
        [SerializeField] private bool useAnimationEvents = true;

        [Header("Frame data (60 fps)")]
        [SerializeField, Min(0)] private int startupFrames = 5;
        [SerializeField, Min(1)] private int activeFrames = 4;
        [SerializeField, Min(0)] private int recoveryFrames = 12;
        [Tooltip("Frame from which the next combo input is accepted. -1 = this attack ends the chain.")]
        [SerializeField] private int comboWindowFrame = 9;

        [Header("Hitbox (relative to the attacker's feet, x mirrored by facing)")]
        [SerializeField] private Vector2 hitboxOffset = new Vector2(0.8f, 1.2f);
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.2f, 1.0f);

        [Header("Effect")]
        [SerializeField] private float damage = 10f;
        [Tooltip("x is away from the attacker, y is up.")]
        [SerializeField] private Vector2 knockback = new Vector2(3f, 1.5f);
        [SerializeField] private float hitStop = 0.06f;
        [SerializeField, Range(0f, 1f)] private float shakeTrauma = 0.25f;

        [Header("Pose")]
        [Tooltip("Lifts the hips back toward standing height during this attack (feet stay planted). " +
                 "0 = clip as authored, 1 = full standing height. For clips that crouch too deep.")]
        [SerializeField, Range(0f, 1f)] private float stanceStraighten = 0f;

        [Header("Movement")]
        [Tooltip("Forward lunge during startup when no target is in snap range.")]
        [SerializeField] private float lungeDistance = 0.8f;

        public string AnimatorState => animatorState;
        public bool UseAnimationEvents => useAnimationEvents;
        public int StartupFrames => startupFrames;
        public int ActiveFrames => activeFrames;
        public int RecoveryFrames => recoveryFrames;
        public int ComboWindowFrame => comboWindowFrame;
        public bool CanChain => comboWindowFrame >= 0;
        public int TotalFrames => startupFrames + activeFrames + recoveryFrames;
        public int ActiveStartFrame => startupFrames;
        public int ActiveEndFrame => startupFrames + activeFrames;

        public float TotalSeconds => FrameTime.ToSeconds(TotalFrames);
        public float StartupSeconds => FrameTime.ToSeconds(startupFrames);
        public float ActiveEndSeconds => FrameTime.ToSeconds(ActiveEndFrame);

        public Vector2 HitboxOffset => hitboxOffset;
        public Vector2 HitboxSize => hitboxSize;
        public float Damage => damage;
        public Vector2 Knockback => knockback;
        public float HitStop => hitStop;
        public float ShakeTrauma => shakeTrauma;
        public float LungeDistance => lungeDistance;
        public float StanceStraighten => stanceStraighten;

#if UNITY_EDITOR
        /// <summary>Editor-only setter used by the data builder to seed new assets.</summary>
        public void EditorInit(string state, int startup, int active, int recovery, int window, Vector2 offset, Vector2 size,
            float dmg, Vector2 kb, float stop, float trauma, float lunge)
        {
            animatorState = state;
            startupFrames = startup;
            activeFrames = active;
            recoveryFrames = recovery;
            comboWindowFrame = window;
            hitboxOffset = offset;
            hitboxSize = size;
            damage = dmg;
            knockback = kb;
            hitStop = stop;
            shakeTrauma = trauma;
            lungeDistance = lunge;
        }

        public void EditorSetUseAnimationEvents(bool value) => useAnimationEvents = value;
#endif
    }
}
