using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Close in on the player. When in range and off cooldown, ask for an attack token; without one,
    /// hover at hold distance so only token holders crowd the player. Closing the gap uses the chase speed
    /// (EnemyTuning.chaseSpeedMultiplier) with either a sped-up walk or the Run animation (runWhenChasing).
    /// Crowds (developer request 2026-12-02): bodies don't collide, so enemies on the same side of the player keep
    /// <c>crowdSpacing</c> behind a nearer ally, and when a nearer ally already holds this side while the other side is
    /// empty, this one walks through the player to the other side (flanks), so he can't herd them all one way.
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
        private float nextFlankTime;
        private const float SameLevel = 2f; // allies further above/below than this aren't in the same crowd

        // Must match the animator state name.
        public override string Name => "Approach";

        public EnemyApproachState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            gait = Gait.Walk; // the driver just played "Approach"
        }

        public override void Exit() => Owner.FlankSide = 0;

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

            var move = Owner.NextAttack;
            float range = move != null ? move.Range : 0f;
            int side = Owner.TargetDx > 0f ? -1 : 1; // which side of the player we're on (+1 = right)

            // Flanking: head for the other side, straight through the player; attack once there.
            // Out of reach (he's up on a platform or below): no flanking, go after him in height first.
            if (!reachable) Owner.FlankSide = 0;
            if (Owner.FlankSide != 0)
            {
                bool arrived = side == Owner.FlankSide && distance >= Mathf.Min(range, t.HoldDistance) * 0.6f;
                if (!arrived || !reachable)
                {
                    float targetX = Owner.TargetX + Owner.FlankSide * Mathf.Max(range * 0.85f, 1f);
                    float toTarget = targetX - Owner.Body.position.x;
                    chasing = Mathf.Abs(toTarget) > 0.3f;
                    desiredSpeed = chasing ? Mathf.Sign(toTarget) * t.MoveSpeed * t.ChaseSpeedMultiplier : 0f;
                    if (AvoidGaps()) return;
                    UpdateGait(t);
                    return;
                }
                Owner.FlankSide = 0;
            }

            // Height: jump up to him, or drop down to him (walking off the edge, or through a one-way platform).
            if (!reachable && Owner.IsGrounded && Owner.TargetGrounded)
            {
                if (Owner.TargetDy > 0f && (Owner.TryJumpToTarget() || Owner.TryClimbToward())) return;
                if (Owner.TargetDy < 0f && Owner.OnOneWay && distance < 2.5f) Owner.DropThrough();
            }

            CountCrowd(side, distance, out int nearerSameSide, out int otherSide, out float furthestAhead);
            if (t.Flanks && reachable && nearerSameSide > 0 && otherSide == 0 && Time.time >= nextFlankTime)
            {
                Owner.FlankSide = -side;
                nextFlankTime = Time.time + t.FlankCooldown;
                return;
            }

            bool ready = Time.time >= Owner.NextAttackTime;
            if (move != null && reachable && ready && distance <= range && Owner.IsGrounded && Owner.TryAcquireToken())
            {
                Machine.ChangeState(Owner.TelegraphState);
                return;
            }

            // Ready (and a token may be free): close to striking range. Otherwise keep a respectful distance.
            // Never closer than spacing behind a nearer ally on this side (bodies pass through each other).
            // Out of reach while he stands up there / down there, close in to jumping or dropping distance instead of
            // hanging back at Hold Distance (not while he's just mid-jump).
            float stop = !reachable && Owner.TargetGrounded ? 0.8f : move != null && ready && reachable ? range * 0.85f : t.HoldDistance;
            if (nearerSameSide > 0) stop = Mathf.Max(stop, furthestAhead + t.CrowdSpacing);
            float direction = Mathf.Sign(Owner.TargetDx);
            chasing = distance > stop + 0.25f;
            if (chasing) desiredSpeed = direction * t.MoveSpeed * t.ChaseSpeedMultiplier;
            else if (distance < stop - 0.75f) desiredSpeed = -direction * t.MoveSpeed * 0.6f; // back off
            else desiredSpeed = 0f;
            if (AvoidGaps()) return; // took off
            UpdateGait(t);
        }

        /// <summary>
        /// About to walk off the edge: fine when he is below and there's ground down there (a ledge); over a gap, jump
        /// across to him if he's within reach, otherwise stop at the edge instead of walking into it.
        /// </summary>
        /// <returns>True when it jumped (now in the Jump state).</returns>
        private bool AvoidGaps()
        {
            if (!Owner.IsGrounded || Mathf.Abs(desiredSpeed) < 0.01f) return false;
            float dir = Mathf.Sign(desiredSpeed);
            var pos = Owner.Body.position;
            float aheadX = pos.x + dir * 0.9f;
            if (Owner.GroundBelow(aheadX, pos.y + 0.5f, 1.2f, out _)) return false; // solid footing ahead
            bool groundFarBelow = Owner.GroundBelow(aheadX, pos.y + 0.5f, 15f, out _);
            if (groundFarBelow && Owner.TargetDy < -0.5f && !Owner.StaysOnLevel) return false; // a ledge down to him: walk off it
            if (Owner.TargetGrounded && Owner.TryJumpToTarget()) return true;
            desiredSpeed = 0f;
            return false;
        }

        /// <summary>
        /// Aware allies around the same player: how many are nearer to him on our side (and the distance of the
        /// furthest of those, which we queue behind), and how many are on (or heading for) the other side.
        /// </summary>
        private void CountCrowd(int side, float distance, out int nearerSameSide, out int otherSide, out float furthestAhead)
        {
            nearerSameSide = 0;
            otherSide = 0;
            furthestAhead = 0f;
            float playerX = Owner.TargetX;
            float y = Owner.Body.position.y;
            var all = EnemyController.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == Owner || other.IsDead || !other.Aware || Mathf.Abs(other.Body.position.y - y) > SameLevel) continue;
                float dx = other.Body.position.x - playerX;
                int otherSideOf = other.FlankSide != 0 ? other.FlankSide : (dx >= 0f ? 1 : -1);
                if (otherSideOf != side) { otherSide++; continue; }
                float d = Mathf.Abs(dx);
                if (d < distance)
                {
                    nearerSameSide++;
                    if (d > furthestAhead) furthestAhead = d;
                }
            }
        }

        private void UpdateGait(EnemyTuning t)
        {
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
            Owner.MoveHorizontal(Owner.AvoidFire(desiredSpeed), dt);
            Owner.ApplyGravity(dt);
        }
    }
}
