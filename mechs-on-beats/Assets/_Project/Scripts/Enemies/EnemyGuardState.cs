using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Enemy block/parry, the same rules as the player's: opens with a parry swing (part of the Attack 2 or
    /// Attack 3 clip), the first ParryWindow deflects, then it blocks until GuardDuration ends; frontal hits
    /// only. Entered via <see cref="EnemyController.TryGuard"/>; today a simple reactive chance triggers it,
    /// the AI pass will decide when to guard.
    /// </summary>
    public class EnemyGuardState : State<EnemyController>
    {
        private static readonly int BlockHash = Animator.StringToHash("Block");
        private static readonly string[] ParryVariants = { "ParryA", "ParryB" };

        private float startedAt;
        private bool blocking;
        private string parryState = ParryVariants[0];

        public EnemyGuardState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name: opens as ParryA/ParryB, settles into "Block".
        public override string Name => blocking ? "Block" : parryState;

        public float GuardAge => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.FaceTarget();
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(Owner.GuardStanceStraighten);
        }

        public override void Tick(float dt)
        {
            if (!blocking && GuardAge >= Owner.ParryAnimDuration)
            {
                blocking = true;
                if (Owner.Animation != null)
                {
                    Owner.Animation.SetStanceStraighten(0f);
                    Owner.Animation.Play(BlockHash, 0.12f);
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
            parryState = ParryVariants[Random.Range(0, ParryVariants.Length)];
            if (Owner.Animation != null)
            {
                Owner.Animation.SetStanceStraighten(0f);
                Owner.Animation.SetGuardHands(false);
            }
        }
    }
}
