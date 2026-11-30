using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Close in on the player. When in range and off cooldown, ask for an attack token; without one,
    /// hover at hold distance so only token holders crowd the player.
    /// </summary>
    public class EnemyApproachState : State<EnemyController>
    {
        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int WalkHash = Animator.StringToHash("Approach");

        private float desiredSpeed;
        private bool showingWalk = true;

        // Must match the animator state name.
        public override string Name => "Approach";

        public EnemyApproachState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            showingWalk = true; // the driver just played "Approach"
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
            if (distance > stop + 0.25f) desiredSpeed = direction * t.MoveSpeed;
            else if (distance < stop - 0.75f) desiredSpeed = -direction * t.MoveSpeed * 0.6f; // back off
            else desiredSpeed = 0f;

            // Swap between walk and idle without leaving the state, only when it changes.
            bool walking = Mathf.Abs(Owner.Body.linearVelocity.x) > 0.3f;
            if (walking != showingWalk && Owner.Animation != null)
            {
                showingWalk = walking;
                Owner.Animation.Play(walking ? WalkHash : IdleHash, 0.12f);
            }
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(desiredSpeed, dt);
            Owner.ApplyGravity(dt);
        }
    }
}
