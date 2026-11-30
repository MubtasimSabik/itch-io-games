using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Guard button. The first moments of the guard are a parry window (a hit then is deflected and the
    /// attacker stunned); holding on turns it into a block (reduced damage, no stagger). Only frontal hits
    /// are guarded. A quick tap still lasts MinGuardTime so it covers its parry window.
    /// </summary>
    public class BlockState : State<PlayerController>
    {
        private float startedAt;

        public BlockState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override string Name => "Block";

        /// <summary>Seconds since the guard went up (GuardRules compares this with the parry window).</summary>
        public float GuardAge => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.Input.GuardPressed.Clear();
            Owner.SetFacing(Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing);
        }

        public override void Tick(float dt)
        {
            if (!Owner.IsGrounded)
            {
                Machine.ChangeState(Owner.Fall);
                return;
            }
            if (!Owner.Input.GuardHeld && Machine.TimeInState >= Owner.Feel.MinGuardTime)
                Machine.ChangeState(Owner.GroundedState);
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, 0f, Owner.Tuning.GroundDeceleration * dt);
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }
    }
}
