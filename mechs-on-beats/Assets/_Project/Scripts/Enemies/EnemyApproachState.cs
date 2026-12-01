using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Close in on the player. When in range and off cooldown, ask for an attack token; without one,
    /// hover at hold distance so only token holders crowd the player. Closing the gap uses the chase speed
    /// (EnemyTuning.chaseSpeedMultiplier) with either a sped-up walk or the Run animation (runWhenChasing).
    /// </summary>
    public class EnemyApproachState : State<EnemyController>
    {
        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int WalkHash = Animator.StringToHash("Approach");
        private static readonly int RunHash = Animator.StringToHash("Chase");
        private static readonly int LocomotionSpeedHash = Animator.StringToHash("LocomotionSpeed");

        private enum Gait { Idle, Walk, Run }

        private float desiredSpeed;
        private bool chasing;
        private Gait gait = Gait.Walk;

        // Must match the animator state name.
        public override string Name => "Approach";

        public EnemyApproachState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            gait = Gait.Walk; // the driver just played "Approach"
        }

        public override void Tick(float dt)
        {
            if (!Owner.HasTarget)
            {
                desiredSpeed = 0f;
                return;
            }

            Owner.FaceTarget();
            var t = Owner.Tuning;
            float distance = Mathf.Abs(Owner.TargetDx);
            bool reachable = Mathf.Abs(Owner.TargetDy) <= t.MaxVerticalReach;
            bool ready = Time.time >= Owner.NextAttackTime;

            var move = Owner.NextAttack;
            float range = move != null ? move.Range : 0f;
            if (move != null && reachable && ready && distance <= range && Owner.IsGrounded && Owner.TryAcquireToken())
            {
                Machine.ChangeState(Owner.TelegraphState);
                return;
            }

            // Ready (and a token may be free): close to striking range. Otherwise keep a respectful distance.
            float stop = move != null && ready && reachable ? range * 0.85f : t.HoldDistance;
            float direction = Mathf.Sign(Owner.TargetDx);
            chasing = distance > stop + 0.25f;
            if (chasing) desiredSpeed = direction * t.MoveSpeed * t.ChaseSpeedMultiplier;
            else if (distance < stop - 0.75f) desiredSpeed = -direction * t.MoveSpeed * 0.6f; // back off
            else desiredSpeed = 0f;

            // Swap between idle, walk and run without leaving the state, only when it changes.
            bool moving = Mathf.Abs(Owner.Body.linearVelocity.x) > 0.3f;
            Gait next = !moving ? Gait.Idle : chasing && t.RunWhenChasing ? Gait.Run : Gait.Walk;
            if (Owner.Animation != null)
            {
                // A faster chase walk plays the walk faster so the feet keep up; running and hovering play at 1x.
                Owner.Animation.SetFloat(LocomotionSpeedHash, chasing && !t.RunWhenChasing ? t.ChaseSpeedMultiplier : 1f);
                if (next != gait)
                {
                    gait = next;
                    Owner.Animation.Play(next == Gait.Idle ? IdleHash : next == Gait.Run ? RunHash : WalkHash, 0.12f);
                }
            }
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(desiredSpeed, dt);
            Owner.ApplyGravity(dt);
        }
    }
}
