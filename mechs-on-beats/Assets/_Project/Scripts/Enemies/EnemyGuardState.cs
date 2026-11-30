using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Enemy block/parry, the same rules as the player's: the first moments parry, after that it blocks,
    /// frontal hits only. Entered via <see cref="EnemyController.TryGuard"/>; today a simple reactive chance
    /// triggers it, the AI pass will decide when to guard.
    /// </summary>
    public class EnemyGuardState : State<EnemyController>
    {
        private static readonly int BlockHash = Animator.StringToHash("Block");

        private float startedAt;
        private bool blocking;

        public EnemyGuardState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name: opens as "Parry", settles into "Block".
        public override string Name => blocking ? "Block" : "Parry";

        public float GuardAge => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.FaceTarget();
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(Owner.GuardStanceStraighten);
        }

        public override void Tick(float dt)
        {
            if (!blocking && GuardAge > Owner.ParryWindow)
            {
                blocking = true;
                if (Owner.Animation != null)
                {
                    Owner.Animation.Play(BlockHash, 0.1f);
                    Owner.Animation.SetGuardHands(true);
                }
            }
            if (Machine.TimeInState >= Owner.Tuning.GuardDuration) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            blocking = false;
            if (Owner.Animation != null)
            {
                Owner.Animation.SetStanceStraighten(0f);
                Owner.Animation.SetGuardHands(false);
            }
        }
    }
}
