using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Flinch from a grounded hit: knocked back, can't act, gives its attack token back.</summary>
    public class EnemyStaggerState : State<EnemyController>
    {
        // Must match the animator state name.
        public override string Name => "Stagger";

        public EnemyStaggerState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.ReleaseToken();
            Owner.Hitbox.Deactivate();
            var kb = Owner.LastKnockback;
            Owner.Body.linearVelocity = new Vector3(kb.x, Mathf.Max(0f, kb.y), 0f);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.Tuning.StaggerTime && Owner.IsGrounded)
                Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt * 0.5f); // slide a little before stopping
            Owner.ApplyGravity(dt);
        }
    }
}
