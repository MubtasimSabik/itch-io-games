using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Enemy block, same rules as the player's: idle legs, IK fists at the face, frontal hits do reduced
    /// damage and don't stagger. Held for BlockDuration. Entered via <see cref="EnemyController.TryBlock"/>.
    /// </summary>
    public class EnemyBlockState : State<EnemyController>
    {
        public EnemyBlockState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name.
        public override string Name => "Block";

        public override void Enter()
        {
            Owner.FaceTarget();
            if (Owner.Animation != null) Owner.Animation.SetGuardHands(true);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.Tuning.BlockDuration) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            if (Owner.Animation != null) Owner.Animation.SetGuardHands(false);
        }
    }
}
