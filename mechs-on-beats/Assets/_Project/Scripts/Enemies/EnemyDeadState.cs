using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Plays the death, tells spawners, then deactivates for pooling; or, with <c>EnemyTuning.keepBody</c> (bosses),
    /// leaves the body lying where it landed: the controller switches off (no AI, out of the active-enemy list the
    /// camera and crowds read) and the body is held still, the animator staying on the death pose.
    /// </summary>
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
            if (Machine.TimeInState < Owner.Tuning.DeathLinger) return;
            if (!Owner.Tuning.KeepBody)
            {
                Owner.gameObject.SetActive(false);
                return;
            }
            // Keep the body, once it has come down (a launched one is still flying).
            if (!Owner.IsGrounded) return;
            Owner.Body.linearVelocity = Vector3.zero;
            Owner.Body.isKinematic = true;
            Owner.enabled = false;
        }

        public override void FixedTick(float dt)
        {
            // Slide to a stop on the ground only, so a launched body keeps flying.
            if (Owner.IsGrounded) Owner.MoveHorizontal(0f, dt * 0.5f);
            Owner.ApplyGravity(dt);
        }
    }
}
