using System;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// EXPERIMENTAL. Down + attack in the air: brief hover, then a fast feet-first drop with the hitbox at the
    /// feet. Connecting bounces the player back up and refreshes the air dash and air hang (the juggle loop);
    /// missing lands with a short recovery. Timed in code, not by animation events: the dive lasts until
    /// something is hit or the ground is reached, so there's no fixed clip length to place events in.
    /// </summary>
    public class DiveStompState : State<PlayerController>
    {
        private static readonly int LandHash = Animator.StringToHash("Land");
        private const float LandBlend = 0.05f;

        private readonly Action<DamageInfo> onHit;
        private AttackData data;
        private bool hitboxOn;
        private bool landed;
        private float landedAt;

        public DiveStompState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine)
        {
            // Cached so subscribing on every Enter doesn't allocate a new delegate.
            onHit = OnHitLanded;
        }

        public override string Name => "DiveStomp";

        public override void Enter()
        {
            data = Owner.DiveStompData;
            Owner.Input.AttackPressed.Clear();
            hitboxOn = false;
            landed = false;
            Owner.Hitbox.HitLanded += onHit;
        }

        public override void Tick(float dt)
        {
            float t = Machine.TimeInState;

            if (!landed && !hitboxOn && t >= data.StartupSeconds)
            {
                hitboxOn = true;
                Owner.Hitbox.Activate(data, Owner.Facing);
            }

            if (!landed && Owner.IsGrounded && t >= data.StartupSeconds)
            {
                landed = true;
                landedAt = t;
                Owner.Hitbox.Deactivate();
                // Show the impact right away; holding the fall pose through the landing lag looked frozen.
                if (Owner.Animation != null) Owner.Animation.Play(LandHash, LandBlend);
            }

            if (landed && t - landedAt >= FrameTime.ToSeconds(data.RecoveryFrames))
                Machine.ChangeState(Owner.GroundedState);
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            if (landed)
            {
                v.x = 0f;
                Owner.Body.linearVelocity = v;
                Owner.ApplyGravity(dt);
                return;
            }

            if (Machine.TimeInState < data.StartupSeconds)
            {
                // Hover: freeze in the air for a beat so the dive reads as a deliberate move.
                v.y = 0f;
                v.x = Mathf.MoveTowards(v.x, 0f, Owner.Tuning.AirDeceleration * 2f * dt);
            }
            else
            {
                v.y = -Owner.Feel.DiveSpeed;
                v.x = Mathf.MoveTowards(v.x, 0f, Owner.Tuning.AirDeceleration * dt);
            }
            Owner.Body.linearVelocity = v;
        }

        public override void Exit()
        {
            Owner.Hitbox.HitLanded -= onHit;
            Owner.Hitbox.Deactivate();
        }

        private void OnHitLanded(DamageInfo info)
        {
            if (landed) return;
            Owner.Hitbox.Deactivate();
            Owner.Bounce(Owner.Feel.DiveBounceVelocity);
            Machine.ChangeState(Owner.Fall);
        }
    }
}
