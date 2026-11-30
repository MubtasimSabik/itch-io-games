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
        private InputAction guard;
        private InputAction attack;
        private InputAction kick;

        public float MoveX { get; private set; }
        public bool DownHeld { get; private set; }
        public bool UpHeld { get; private set; }
        public bool JumpHeld { get; private set; }

        public TimeWindow JumpPressed { get; } = new TimeWindow();
        /// <summary>Block (hold) / parry (timed tap) button: the old dash button.</summary>
        public TimeWindow GuardPressed { get; } = new TimeWindow();
        public bool GuardHeld { get; private set; }
        /// <summary>True after a double-tap until that direction is released.</summary>
        public bool Running => run.Running;
        /// <summary>Set by the controller from MovementTuning so it stays live-tunable.</summary>
        public float RunTapWindow { get; set; } = 0.25f;

        private readonly DoubleTapRun run = new DoubleTapRun();
        public TimeWindow AttackPressed { get; } = new TimeWindow();
        public TimeWindow KickPressed { get; } = new TimeWindow();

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

            guard = new InputAction("Guard", InputActionType.Button);
            guard.AddBinding("<Keyboard>/leftShift");
            guard.AddBinding("<Keyboard>/k");
            guard.AddBinding("<Gamepad>/buttonEast");
            guard.AddBinding("<Gamepad>/rightTrigger");

            attack = new InputAction("Attack", InputActionType.Button);
            attack.AddBinding("<Keyboard>/j");
            attack.AddBinding("<Mouse>/leftButton");
            attack.AddBinding("<Gamepad>/buttonWest");

            kick = new InputAction("Kick", InputActionType.Button);
            kick.AddBinding("<Keyboard>/l");
            kick.AddBinding("<Mouse>/rightButton");
            kick.AddBinding("<Gamepad>/buttonNorth");
        }

        private void OnEnable()
        {
            move.Enable();
            down.Enable();
            up.Enable();
            jump.Enable();
            guard.Enable();
            attack.Enable();
            kick.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            down.Disable();
            up.Disable();
            jump.Disable();
            guard.Disable();
            attack.Disable();
            kick.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            down.Dispose();
            up.Dispose();
            jump.Dispose();
            guard.Dispose();
            attack.Dispose();
            kick.Dispose();
        }

        private void Update()
        {
            float x = move.ReadValue<float>();
            MoveX = Mathf.Abs(x) < stickDeadzone ? 0f : Mathf.Clamp(x, -1f, 1f);
            DownHeld = down.IsPressed();
            UpHeld = up.IsPressed();
            JumpHeld = jump.IsPressed();
            GuardHeld = guard.IsPressed();

            float now = Time.time;
            run.Update(MoveX, 0.1f, RunTapWindow, now);
            if (jump.WasPressedThisFrame()) JumpPressed.Mark(now);
            if (guard.WasPressedThisFrame()) GuardPressed.Mark(now);
            if (attack.WasPressedThisFrame()) AttackPressed.Mark(now);
            if (kick.WasPressedThisFrame()) KickPressed.Mark(now);
        }
    }
}
