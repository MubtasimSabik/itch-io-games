using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Knocked back by an enemy hit, or left open after being parried; no control until it ends.
    /// I-frames (normal hits only) run longer than this.
    /// </summary>
    public class HitstunState : State<PlayerController>
    {
        public HitstunState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.Hitbox.Deactivate();
            Owner.SetVelocity(Owner.LastKnockback);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState < Owner.StunDuration) return;
            Machine.ChangeState(Owner.IsGrounded ? Owner.GroundedState : Owner.Fall);
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            v.x = UnityEngine.Mathf.MoveTowards(v.x, 0f, Owner.Tuning.AirDeceleration * dt);
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }
    }
}
