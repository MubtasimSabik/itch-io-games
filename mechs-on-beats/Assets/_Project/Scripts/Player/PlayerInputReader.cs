using NeonRhythmBrawl.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Reads keyboard + gamepad every frame and stamps button presses into buffers, so the
    /// FixedUpdate-driven controller never misses a press that happened between physics steps.
    /// Bindings are built in code to keep them in version-controlled C# rather than an asset.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.9f)] private float stickDeadzone = 0.25f;

        private InputAction move;
        private InputAction down;
        private InputAction up;
        private InputAction jump;
        private InputAction block;
        private InputAction attack;
        private InputAction kick;

        public float MoveX { get; private set; }
        public bool DownHeld { get; private set; }
        public bool UpHeld { get; private set; }
        public bool JumpHeld { get; private set; }

        public TimeWindow JumpPressed { get; } = new TimeWindow();
        /// <summary>Guard button pressed (L): the guard starts in block pose and parries hits in its first moments.</summary>
        public TimeWindow GuardPressed { get; } = new TimeWindow();
        /// <summary>Guard button held: keeps blocking.</summary>
        public bool BlockHeld { get; private set; }
        /// <summary>Whether the start of a guard parries (off while the tutorial only teaches blocking).</summary>
        public bool ParryAllowed => Can(PlayerControls.Parry);
        /// <summary>True after a double-tap until that direction is released.</summary>
        public bool Running => run.Running;
        /// <summary>Set by the controller from MovementTuning so it stays live-tunable.</summary>
        public float RunTapWindow { get; set; } = 0.25f;

        /// <summary>
        /// A more forgiving double-tap for the on-screen stick (set by UI.TouchControls; 0 = off): this window between
        /// the two pushes, and the stick counts as let go below <see cref="TouchRunLevel"/> of a full push, so a quick
        /// flick back and forth runs without returning to the centre or lifting the thumb.
        /// </summary>
        public float TouchRunWindow { get; set; }
        public float TouchRunLevel { get; set; } = 0.5f;

        private readonly DoubleTapRun run = new DoubleTapRun();
        public TimeWindow AttackPressed { get; } = new TimeWindow();
        public TimeWindow KickPressed { get; } = new TimeWindow();
        /// <summary>
        /// Signed distance (s) from the nearest beat when attack or kick was last pressed, read off the audio clock
        /// at the press; NaN if the song wasn't playing. Attacks are judged on this, not on when the hit lands.
        /// </summary>
        public float LastStrikeBeatOffset { get; private set; } = float.NaN;

        /// <summary>Controls that respond (the tutorial unlocks them lesson by lesson). Locked ones read as idle.</summary>
        public PlayerControls Allowed { get; set; } = PlayerControls.All;

        private bool Can(PlayerControls control) => (Allowed & control) != 0;

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick/x");
            move.AddBinding("<Gamepad>/dpad/x");

            down = new InputAction("Down", InputActionType.Button);
            down.AddBinding("<Keyboard>/s");
            down.AddBinding("<Keyboard>/downArrow");
            down.AddBinding("<Gamepad>/leftStick/down");
            down.AddBinding("<Gamepad>/dpad/down");

            // Up is aim (air uppercut), so jump lives on Space / A only.
            up = new InputAction("Up", InputActionType.Button);
            up.AddBinding("<Keyboard>/w");
            up.AddBinding("<Keyboard>/upArrow");
            up.AddBinding("<Gamepad>/leftStick/up");
            up.AddBinding("<Gamepad>/dpad/up");

            jump = new InputAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            // Mapping: punch J, kick K, guard L (tap = parry, hold = block).
            block = new InputAction("Guard", InputActionType.Button);
            block.AddBinding("<Keyboard>/l");
            block.AddBinding("<Gamepad>/buttonEast");
            block.AddBinding("<Gamepad>/rightTrigger");

            attack = new InputAction("Attack", InputActionType.Button);
            attack.AddBinding("<Keyboard>/j");
            attack.AddBinding("<Gamepad>/buttonWest");

            kick = new InputAction("Kick", InputActionType.Button);
            kick.AddBinding("<Keyboard>/k");
            kick.AddBinding("<Gamepad>/buttonNorth");
        }

        private void OnEnable()
        {
            move.Enable();
            down.Enable();
            up.Enable();
            jump.Enable();
            block.Enable();
            attack.Enable();
            kick.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            down.Disable();
            up.Disable();
            jump.Disable();
            block.Disable();
            attack.Disable();
            kick.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            down.Dispose();
            up.Dispose();
            jump.Dispose();
            block.Dispose();
            attack.Dispose();
            kick.Dispose();
        }

        private void Update()
        {
            float x = Can(PlayerControls.Move) ? move.ReadValue<float>() : 0f;
            MoveX = Mathf.Abs(x) < stickDeadzone ? 0f : Mathf.Clamp(x, -1f, 1f);
            DownHeld = down.IsPressed();
            UpHeld = up.IsPressed();
            JumpHeld = Can(PlayerControls.Jump) && jump.IsPressed();
            bool canGuard = Can(PlayerControls.Block) || Can(PlayerControls.Parry);
            BlockHeld = canGuard && block.IsPressed();

            // Presses during the pause menu must not fire attacks/jumps on resume (Time.time is frozen, so a
            // buffered press would still look fresh).
            if (GamePause.IsPaused) return;

            float now = Time.time;
            bool touchRun = TouchRunWindow > 0f;
            run.Update(Can(PlayerControls.Run) ? MoveX : 0f, touchRun ? TouchRunLevel : 0.1f,
                touchRun ? TouchRunWindow : RunTapWindow, now);
            if (Can(PlayerControls.Jump) && jump.WasPressedThisFrame()) JumpPressed.Mark(now);
            if (canGuard && block.WasPressedThisFrame()) GuardPressed.Mark(now);
            bool attackNow = Can(PlayerControls.Punch) && attack.WasPressedThisFrame();
            bool kickNow = Can(PlayerControls.Kick) && kick.WasPressedThisFrame();
            if (attackNow) AttackPressed.Mark(now);
            if (kickNow) KickPressed.Mark(now);
            if (attackNow || kickNow)
            {
                var clock = BeatClock.Instance;
                LastStrikeBeatOffset = clock != null && clock.IsPlaying ? clock.OffsetFromNearestBeat() : float.NaN;
            }
        }
    }
}
