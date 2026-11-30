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
        private static readonly int BlockHash = Animator.StringToHash("Block");

        private float startedAt;
        private bool blocking;

        public BlockState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        // Opens as "Parry" (animator + overlay), switches to "Block" once the parry window has passed.
        public override string Name => blocking ? "Block" : "Parry";

        /// <summary>Seconds since the guard went up (GuardRules compares this with the parry window).</summary>
        public float GuardAge => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.Input.GuardPressed.Clear();
            // Sword_Block crouches; straighten it so the parry reads as a sharp deflect.
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(Owner.Feel.GuardStanceStraighten);
            Owner.SetFacing(Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing);
        }

        public override void Tick(float dt)
        {
            if (!blocking && GuardAge > Owner.Feel.ParryWindow)
            {
                blocking = true;
                if (Owner.Animation != null)
                {
                    Owner.Animation.Play(BlockHash, 0.1f);
                    Owner.Animation.SetGuardHands(true);
                }
            }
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

        public override void Exit()
        {
            blocking = false; // next guard opens on the parry pose again
            if (Owner.Animation != null)
            {
                Owner.Animation.SetStanceStraighten(0f);
                Owner.Animation.SetGuardHands(false);
            }
        }
    }
}
