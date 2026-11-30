using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    /// <summary>Rising part of a jump. Releasing jump early cuts upward speed once (variable height).</summary>
    public class JumpState : State<PlayerController>
    {
        private bool cut;

        public JumpState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            cut = false;
            Owner.StartJump();
        }

        public override void Tick(float dt)
        {
            if (!cut && !Owner.Input.JumpHeld)
            {
                Owner.CutJump();
                cut = true;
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
            if (Owner.WantsDash && Owner.CanDash)
            {
                Machine.ChangeState(Owner.Dash);
                return;
            }
            if (Owner.Body.linearVelocity.y <= 0f) Machine.ChangeState(Owner.Fall);
        }

        public override void FixedTick(float dt)
        {
            Owner.ApplyHorizontal(dt, airborne: true);
            Owner.ApplyGravity(dt);
        }
    }
}
