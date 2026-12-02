using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Guard button (L). Idle legs, IK fists in front of the face. Every guard starts here: a frontal hit in the first
    /// ParryWindow is parried (PlayerController then plays <see cref="ParryState"/> as the deflect), later ones are
    /// blocked (reduced damage, no stagger). Released within GuardTapTime it was a tap: straight into the parry
    /// swing. Held, it keeps blocking.
    /// </summary>
    public class BlockState : State<PlayerController>
    {
        public BlockState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        private float startedAt;

        public override string Name => "Block";

        /// <summary>Seconds since the guard went up.</summary>
        public float Age => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.Input.GuardPressed.Clear();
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
            if (Owner.Input.BlockHeld)
            {
                if (Owner.CanGuard) return;
                // Out of stamina: the guard drops (he can't block until he has enough again).
                Machine.ChangeState(Owner.GroundedState);
                return;
            }
            // Released: a quick tap plays the parry swing (its window still counts from the press); a release after
            // holding just lowers the guard.
            if (Owner.Input.ParryAllowed && Age <= Owner.Feel.GuardTapTime)
            {
                Owner.Parry.Prepare(startedAt + Owner.Feel.ParryWindow);
                Machine.ChangeState(Owner.Parry);
                return;
            }
            Machine.ChangeState(Owner.GroundedState);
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
