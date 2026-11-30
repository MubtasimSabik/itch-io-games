using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    /// <summary>Airborne and not rising. Coyote jumps and buffered landings are resolved here.</summary>
    public class FallState : State<PlayerController>
    {
        public FallState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Tick(float dt)
        {
            if (Owner.IsGrounded)
            {
                // A jump buffered before touching down is picked up by the grounded state next frame.
                Machine.ChangeState(Owner.GroundedState);
                return;
            }
            if (Owner.WantsJump && Owner.CanJump)
            {
                Machine.ChangeState(Owner.Jump);
                return;
            }
            if (Owner.WantsAttack)
            {
                Owner.StartAirAttack();
                return;
            }
            if (Owner.WantsKick)
            {
                Owner.StartAirKick();
                return;
            }
            if (Owner.WantsDash && Owner.CanDash) Machine.ChangeState(Owner.Dash);
        }

        public override void FixedTick(float dt)
        {
            Owner.ApplyHorizontal(dt, airborne: true);
            Owner.ApplyGravity(dt);
        }
    }
}
