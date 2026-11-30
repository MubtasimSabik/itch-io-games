using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Air punch, air uppercut and flying kick. Keeps air control, and the first air attack of each airtime
    /// gets a brief hang (reduced gravity through its active frames) so hits connect instead of whiffing past.
    /// Landing cancels the attack.
    /// </summary>
    public class AirAttackState : AttackStateBase
    {
        private bool hang;

        public AirAttackState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public void Prepare(AttackData attack) => pending = attack;

        public override void Enter()
        {
            BeginAttack();

            hang = Owner.AirHangAvailable;
            if (hang)
            {
                Owner.AirHangAvailable = false;
                var v = Owner.Body.linearVelocity;
                if (v.y < 0f) v.y = 0f; // catch the fall so the hang reads
                Owner.Body.linearVelocity = v;
            }
        }

        public override void Tick(float dt)
        {
            if (Owner.IsGrounded && Machine.TimeInState > 0.05f)
            {
                Machine.ChangeState(Owner.GroundedState);
                return;
            }

            float t = Machine.TimeInState;
            RunTimingFallback(t);
            if (t >= data.TotalSeconds) Machine.ChangeState(Owner.Fall);
        }

        public override void FixedTick(float dt)
        {
            Owner.ApplyHorizontal(dt, airborne: true);
            bool hanging = hang && Machine.TimeInState < data.ActiveEndSeconds;
            Owner.ApplyGravity(hanging ? dt * Owner.Feel.AirAttackGravityScale : dt);
        }
    }
}
