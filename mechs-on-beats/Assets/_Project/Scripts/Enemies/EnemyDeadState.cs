using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Plays the death, tells spawners, then deactivates for pooling.</summary>
    public class EnemyDeadState : State<EnemyController>
    {
        // Must match the animator state name.
        public override string Name => "Dead";

        public EnemyDeadState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.ReleaseToken();
            Owner.Hitbox.Deactivate();
            Owner.Hurtbox.Invulnerable = true;
            var kb = Owner.DeathLaunch;
            Owner.Body.linearVelocity = new Vector3(kb.x, Mathf.Max(0f, kb.y), 0f);
            GameEvents.RaiseEnemyKilled(Owner.gameObject);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.Tuning.DeathLinger) Owner.gameObject.SetActive(false);
        }

        public override void FixedTick(float dt)
        {
            // Slide to a stop on the ground only, so a launched body keeps flying.
            if (Owner.IsGrounded) Owner.MoveHorizontal(0f, dt * 0.5f);
            Owner.ApplyGravity(dt);
        }
    }
}
