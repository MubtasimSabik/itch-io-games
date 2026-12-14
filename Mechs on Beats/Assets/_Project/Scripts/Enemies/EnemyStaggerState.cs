using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Flinch from a grounded hit: slides back with its feet on the floor (no hop: a hop made it count as airborne,
    /// so the next combo hit launched it into KnockedDown), can't act, gives its attack token back.
    /// </summary>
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
            Owner.Body.linearVelocity = new Vector3(kb.x, 0f, 0f);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.StunDuration && Owner.IsGrounded)
                Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt * 0.5f); // slide a little before stopping
            Owner.ApplyGravity(dt);
        }
    }
}
