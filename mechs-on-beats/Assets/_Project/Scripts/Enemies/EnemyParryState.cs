using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Enemy parry, same rules as the player's: a slice of the Attack 2 / Attack 3 swing; frontal hits in
    /// the first ParryWindow are deflected and the attacker stunned, mistimed ones land in full.
    /// Entered via <see cref="EnemyController.TryParry"/>.
    /// </summary>
    public class EnemyParryState : State<EnemyController>
    {
        private static readonly string[] Variants = { "ParryA", "ParryB" };
        private static readonly int[] VariantHashes = { Animator.StringToHash(Variants[0]), Animator.StringToHash(Variants[1]) };

        private int variant;
        private float startedAt;

        public EnemyParryState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        // Must match the animator state name.
        public override string Name => Variants[variant];

        public float Age => Time.time - startedAt;

        public override void Enter()
        {
            startedAt = Time.time;
            Owner.FaceTarget();
            if (Owner.Animation != null)
            {
                Owner.Animation.PlayAt(VariantHashes[variant], 0.05f, Owner.ParryClipStart);
                Owner.Animation.SetStanceStraighten(Owner.GuardStanceStraighten);
            }
        }

        public override void Tick(float dt)
        {
            if (Machine.TimeInState >= Owner.ParryAnimDuration) Machine.ChangeState(Owner.Approach);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            variant = Random.Range(0, Variants.Length);
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(0f);
        }
    }
}
