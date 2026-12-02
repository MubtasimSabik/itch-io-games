using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Unaware: wanders around its home spot at a stroll, pausing between points. Leaves when the controller's
    /// awareness check spots the player (or it gets hit), and comes back here when it loses them.
    /// </summary>
    public class EnemyPatrolState : State<EnemyController>
    {
        private static readonly int IdleHash = Animator.StringToHash("Idle");
        private static readonly int WalkHash = Animator.StringToHash("Patrol");

        private float targetX;
        private float pauseUntil;
        private bool walking;
        private float desiredSpeed;

        // Must match the animator state name.
        public override string Name => "Patrol";

        public EnemyPatrolState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.ReleaseToken();
            walking = true; // the driver just played "Patrol" (walk)
            PickPoint();
        }

        public override void Tick(float dt)
        {
            var t = Owner.Tuning;
            if (Time.time < pauseUntil)
            {
                desiredSpeed = 0f;
                SetWalking(false);
                return;
            }

            float dx = targetX - Owner.Body.position.x;
            if (Mathf.Abs(dx) < 0.25f)
            {
                pauseUntil = Time.time + Random.Range(t.PatrolPause.x, t.PatrolPause.y);
                PickPoint();
                return;
            }
            int dir = dx > 0f ? 1 : -1;
            Owner.SetFacing(dir);
            desiredSpeed = Owner.AvoidFire(dir * t.MoveSpeed * t.PatrolSpeedScale);
            if (Mathf.Abs(desiredSpeed) > 0.01f) Owner.SetFacing(desiredSpeed > 0f ? 1 : -1);
            SetWalking(Mathf.Abs(desiredSpeed) > 0.01f); // waiting at a vent stands still
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(desiredSpeed, dt);
            Owner.ApplyGravity(dt);
        }

        // Somewhere else within the patrol radius of home (at least a step away, so it actually walks).
        private void PickPoint()
        {
            float r = Owner.Tuning.PatrolRadius;
            float x = Owner.Body.position.x;
            for (int i = 0; i < 4; i++)
            {
                targetX = Owner.HomeX + Random.Range(-r, r);
                if (Mathf.Abs(targetX - x) > 0.75f) break;
            }
        }

        private void SetWalking(bool on)
        {
            if (on == walking || Owner.Animation == null) return;
            walking = on;
            Owner.Animation.Play(on ? WalkHash : IdleHash, 0.15f);
        }
    }
}
