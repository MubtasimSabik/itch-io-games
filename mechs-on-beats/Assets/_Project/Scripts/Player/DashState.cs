using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Fixed-speed horizontal burst with gravity off. One per airtime in the air (refreshed on landing);
    /// on the ground it's limited by a cooldown instead.
    /// </summary>
    public class DashState : State<PlayerController>
    {
        private int direction;

        public DashState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.Input.DashPressed.Clear();
            direction = Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing;
            Owner.SetFacing(direction);
            if (!Owner.IsGrounded) Owner.AirDashAvailable = false;
            Owner.SetVelocity(new Vector2(direction * Owner.Tuning.DashSpeed, 0f));
        }

        public override void Tick(float dt)
        {
            // Jump out of a ground dash keeps the run going; feels better than eating the input.
            if (Owner.IsGrounded && Owner.WantsJump && Owner.CanJump)
            {
                Machine.ChangeState(Owner.Jump);
                return;
            }
            // Dash-cancel into the combo: the classic gap-closer.
            if (Owner.IsGrounded && Owner.WantsAttack)
            {
                Owner.StartCombo();
                return;
            }
            if (Owner.IsGrounded && Owner.WantsKick)
            {
                Owner.StartKick();
                return;
            }
            if (Machine.TimeInState < Owner.Tuning.DashDuration) return;
            Machine.ChangeState(Owner.IsGrounded ? Owner.GroundedState : Owner.Fall);
        }

        public override void FixedTick(float dt)
        {
            Owner.SetVelocity(new Vector2(direction * Owner.Tuning.DashSpeed, 0f));
        }

        public override void Exit()
        {
            // Drop to run speed so the dash ends crisply instead of sliding for half a second.
            var v = Owner.Body.linearVelocity;
            v.x = direction * Owner.Tuning.MaxRunSpeed;
            Owner.Body.linearVelocity = v;
            Owner.MarkDashEnded();
        }
    }
}
