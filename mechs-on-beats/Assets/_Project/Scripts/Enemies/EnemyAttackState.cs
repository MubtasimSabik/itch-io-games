using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// The strike, entered exactly on the beat. The punch clip resumes from its impact frame and the hitbox
    /// is live for the attack's active frames. Code-timed (not animation events) because the timing comes
    /// from the beat clock, not the clip.
    /// </summary>
    public class EnemyAttackState : State<EnemyController>
    {
        private AttackData data;
        private bool hitboxOn;

        // Must match the animator state name: AttackPunch, AttackKick…
        public override string Name => Owner.NextAttack != null ? Owner.NextAttack.AttackStateName : "Attack";

        public EnemyAttackState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            var move = Owner.NextAttack;
            data = move.Attack;
            // The driver already cross-faded to this state from 0; jump to the impact pose instead.
            if (Owner.Animation != null) Owner.Animation.PlayAt(move.AttackStateHash, 0.02f, move.ImpactNormalized);
            Owner.Hitbox.Activate(data, Owner.Facing);
            hitboxOn = true;
            if (move.IsLeap && ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(data.ShakeTrauma);
        }

        public override void Tick(float dt)
        {
            float t = Machine.TimeInState;
            if (hitboxOn && t >= FrameTime.ToSeconds(data.ActiveFrames))
            {
                Owner.Hitbox.Deactivate();
                hitboxOn = false;
            }
            if (t >= FrameTime.ToSeconds(data.ActiveFrames + data.RecoveryFrames))
                Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            Owner.SetIgnorePlayerCollision(false);
            Owner.Hitbox.Deactivate();
            Owner.ReleaseToken();
            Owner.NextAttackTime = Time.time + Owner.Tuning.AttackCooldown;
            Owner.PickNextAttack();
        }
    }
}
