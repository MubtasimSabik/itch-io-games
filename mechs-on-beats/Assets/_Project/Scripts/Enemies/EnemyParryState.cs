using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Enemy parry, same rules as the player's: the Attack 2 backhand on the arms-only layer; frontal hits in
    /// the first ParryWindow are deflected and the attacker stunned, mistimed ones land in full.
    /// Entered via <see cref="EnemyController.TryParry"/>.
    /// </summary>
    public class EnemyParryState : State<EnemyController>
    {
        private static readonly int ParryHash = Animator.StringToHash("Parry");

        private float startedAt;

        public EnemyParryState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name.
        public override string Name => "Parry";

        public float Age => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.FaceTarget();
            if (Owner.Animation != null) Owner.Animation.PlayAt(ParryHash, 0.05f, Owner.ParryClipStart);
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.ParryDuration) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }
    }
}
