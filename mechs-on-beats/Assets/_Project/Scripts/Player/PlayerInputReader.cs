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
        private InputAction dash;
        private InputAction attack;
        private InputAction kick;

        public float MoveX { get; private set; }
        public bool DownHeld { get; private set; }
        public bool UpHeld { get; private set; }
        public bool JumpHeld { get; private set; }

        public TimeWindow JumpPressed { get; } = new TimeWindow();
        public TimeWindow DashPressed { get; } = new TimeWindow();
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

            dash = new InputAction("Dash", InputActionType.Button);
            dash.AddBinding("<Keyboard>/leftShift");
            dash.AddBinding("<Keyboard>/k");
            dash.AddBinding("<Gamepad>/buttonEast");
            dash.AddBinding("<Gamepad>/rightTrigger");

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
            dash.Enable();
            attack.Enable();
            kick.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            down.Disable();
            up.Disable();
            jump.Disable();
            dash.Disable();
            attack.Disable();
            kick.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            down.Dispose();
            up.Dispose();
            jump.Dispose();
            dash.Dispose();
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

            float now = Time.time;
            if (jump.WasPressedThisFrame()) JumpPressed.Mark(now);
            if (dash.WasPressedThisFrame()) DashPressed.Mark(now);
            if (attack.WasPressedThisFrame()) AttackPressed.Mark(now);
            if (kick.WasPressedThisFrame()) KickPressed.Mark(now);
        }
    }
}
