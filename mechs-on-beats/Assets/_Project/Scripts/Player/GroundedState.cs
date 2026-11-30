using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    /// <summary>Shared exits for Idle, Walk and Run so all react to jump, attacks, drop and ledges identically.</summary>
    public abstract class GroundedState : State<PlayerController>
    {
        protected GroundedState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        /// <summary>Returns true if it changed state; callers should stop ticking when it does.</summary>
        protected bool TryCommonTransitions()
        {
            if (Owner.WantsDropThrough)
            {
                Owner.StartDropThrough();
                Machine.ChangeState(Owner.Fall);
                return true;
            }
            if (Owner.WantsJump && Owner.CanJump)
            {
                Machine.ChangeState(Owner.Jump);
                return true;
            }
            if (Owner.WantsAttack)
            {
                Owner.StartCombo();
                return true;
            }
            if (Owner.WantsKick)
            {
                Owner.StartKick();
                return true;
            }
            if (Owner.WantsParry)
            {
                Machine.ChangeState(Owner.Parry);
                return true;
            }
            if (Owner.WantsBlock)
            {
                Machine.ChangeState(Owner.Block);
                return true;
            }
            if (!Owner.IsGrounded)
            {
                Machine.ChangeState(Owner.Fall);
                return true;
            }
            return false;
        }

        public override void FixedTick(float dt)
        {
            Owner.ApplyHorizontal(dt, airborne: false);
            Owner.ApplyGravity(dt);
        }
    }
}
