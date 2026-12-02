using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// A ballistic jump to a landing spot next to the player (developer 2026-12-02: every bot, bosses too, can jump
    /// to follow the player onto platforms and across gaps). The approach state decides and aims it
    /// (<see cref="EnemyController.TryJumpToTarget"/>); here the enemy just flies under gravity, no steering, and goes
    /// back to approaching once it lands. One-way platforms let it pass up through them and catch it on the way down.
    /// </summary>
    public class EnemyJumpState : State<EnemyController>
    {
        private Vector3 launchVelocity;

        // Must match the animator state name.
        public override string Name => "Jump";

        public EnemyJumpState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        /// <summary>Set before entering: the take-off velocity.</summary>
        public void Prepare(Vector3 velocity) => launchVelocity = velocity;

        public override void Enter()
        {
            Owner.FaceTarget();
            Owner.Body.linearVelocity = launchVelocity;
        }

        public override void Tick(float dt)
        {
            // Landed (after leaving the ground), or something went wrong and it's been airborne too long.
            if ((Machine.TimeInState > 0.15f && Owner.IsGrounded) || Machine.TimeInState > 3f)
                Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt) => Owner.ApplyGravity(dt);
    }
}
