using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Launched (uppercut, or any hit while airborne): flies, can be juggled in the air (each hit re-enters
    /// this state), then lies briefly and gets up. Can be hit while down unless EnemyTuning.knockdownInvulnerable
    /// (anti-pinning) is on; the developer turned that off because it ate follow-up hits.
    /// </summary>
    public class EnemyKnockedDownState : State<EnemyController>
    {
        private bool landed;
        private float landedAt;

        public EnemyKnockedDownState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override string Name => "KnockedDown";

        public override void Enter()
        {
            Owner.ReleaseToken();
            Owner.Hitbox.Deactivate();
            var kb = Owner.LastKnockback;
            Owner.Body.linearVelocity = new Vector3(kb.x, kb.y, 0f);
            landed = false;
        }

        public override void Tick(float dt)
        {
            float t = Machine.TimeInState;
            if (!landed && Owner.IsGrounded && t > 0.1f)
            {
                landed = true;
                landedAt = t;
                Owner.Hurtbox.Invulnerable = Owner.Tuning.KnockdownInvulnerable;
            }
            if (landed && t - landedAt >= Owner.Tuning.GetUpTime) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt * (landed ? 1f : 0.15f));
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            Owner.Hurtbox.Invulnerable = false;
        }
    }
}
