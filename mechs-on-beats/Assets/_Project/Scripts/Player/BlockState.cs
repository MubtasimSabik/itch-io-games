using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Block button (hold). Idle legs, IK fists in front of the face; frontal hits do reduced damage and
    /// don't stagger. Parrying is its own button and state.
    /// </summary>
    public class BlockState : State<PlayerController>
    {
        public BlockState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override string Name => "Block";

        public override void Enter()
        {
            Owner.SetFacing(Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing);
            if (Owner.Animation != null) Owner.Animation.SetGuardHands(true);
        }

        public override void Tick(float dt)
        {
            if (!Owner.IsGrounded)
            {
                Machine.ChangeState(Owner.Fall);
                return;
            }
            if (!Owner.Input.BlockHeld) Machine.ChangeState(Owner.GroundedState);
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, 0f, Owner.Tuning.GroundDeceleration * dt);
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            if (Owner.Animation != null) Owner.Animation.SetGuardHands(false);
        }
    }
}
