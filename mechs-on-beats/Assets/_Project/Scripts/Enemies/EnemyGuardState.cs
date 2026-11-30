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
        private float startedAt;

        public EnemyGuardState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name.
        public override string Name => "Block";

        public float GuardAge => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.FaceTarget();
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.Tuning.GuardDuration) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }
    }
}
