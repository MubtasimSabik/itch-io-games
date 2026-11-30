using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// One state for the whole ground combo; <see cref="Prepare"/> picks the step and re-entering the state
    /// starts the next one. Hitbox timing comes from animation events written from AttackData; a timing
    /// fallback keeps attacks working (with a warning) if the events were never synced.
    /// </summary>
    public class AttackState : State<PlayerController>
    {
        private static readonly string[] StepNames = { "Attack1", "Attack2", "Attack3", "Attack4", "Attack5" };
        private static bool warnedMissingEvents;

        private int step;
        private AttackData data;
        private int direction;
        private float lungeSpeed;
        private float lungeTime;
        private bool comboWindowOpen;
        private bool hitboxEventSeen;
        private bool usingFallback;

        public AttackState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override string Name => StepNames[step];
        public int Step => step;

        /// <summary>Call before ChangeState so the animator and overlay see the right step name.</summary>
        public void Prepare(int comboStep)
        {
            step = Mathf.Clamp(comboStep, 0, Mathf.Min(Owner.Combo.Length, StepNames.Length) - 1);
        }

        public override void Enter()
        {
            data = Owner.Combo[step];
            Owner.Input.AttackPressed.Clear();
            comboWindowOpen = false;
            hitboxEventSeen = false;
            usingFallback = false;

            direction = Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing;
            float distance = data.LungeDistance;

            // Free-flow: if an enemy is in range on that side, turn to face it (and optionally close the gap).
            if (Owner.TryFindSnapTarget(direction, out var target))
            {
                float dx = target.x - Owner.Body.position.x;
                direction = dx >= 0f ? 1 : -1;
                if (Owner.Feel.SnapClosesGap) distance = Mathf.Max(0f, Mathf.Abs(dx) - Owner.Feel.SnapStopDistance);
            }
            Owner.SetFacing(direction);

            lungeTime = Mathf.Max(data.StartupSeconds, 1f / 30f);
            lungeSpeed = distance / lungeTime;

            // No lunge means plant the feet: kill run momentum so the attack doesn't slide forward.
            if (lungeSpeed <= 0f)
            {
                var v = Owner.Body.linearVelocity;
                v.x = 0f;
                Owner.Body.linearVelocity = v;
            }
        }

        public override void Tick(float dt)
        {
            float t = Machine.TimeInState;
            RunTimingFallback(t);

            if (comboWindowOpen && data.CanChain && step + 1 < Owner.Combo.Length && Owner.WantsAttack)
            {
                Prepare(step + 1);
                Machine.ChangeState(this);
                return;
            }

            if (t >= data.TotalSeconds)
            {
                Machine.ChangeState(Owner.IsGrounded ? Owner.GroundedState : Owner.Fall);
            }
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            if (lungeSpeed <= 0f) v.x = 0f;
            else if (Machine.TimeInState < lungeTime) v.x = direction * lungeSpeed;
            else v.x = Mathf.MoveTowards(v.x, 0f, Owner.Tuning.GroundDeceleration * dt);
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            Owner.Hitbox.Deactivate();
        }

        // ---------- Animation events (via AnimationEventRelay → PlayerController) ----------

        public void HandleHitboxOn()
        {
            hitboxEventSeen = true;
            Owner.Hitbox.Activate(data, direction);
        }

        public void HandleHitboxOff() => Owner.Hitbox.Deactivate();

        public void HandleComboWindowOpen() => comboWindowOpen = true;

        /// <summary>
        /// If the clip carries no events (Sync Attack Events not run), drive the same timings from the data
        /// so the game still plays, and say so once.
        /// </summary>
        private void RunTimingFallback(float t)
        {
            if (hitboxEventSeen) return;
            float activeStart = data.StartupSeconds + 2f / AttackData.FramesPerSecond; // grace for event jitter
            if (!usingFallback && t >= activeStart)
            {
                usingFallback = true;
                if (!warnedMissingEvents)
                {
                    warnedMissingEvents = true;
                    Debug.LogWarning($"[AttackState] No HitboxOn event from '{data.AnimatorState}'. Using frame-data timing. Run NRB/Sync Attack Events.");
                }
                Owner.Hitbox.Activate(data, direction);
            }
            if (usingFallback)
            {
                if (t >= data.ActiveEndSeconds) Owner.Hitbox.Deactivate();
                if (data.CanChain && t >= FrameTime.ToSeconds(data.ComboWindowFrame)) comboWindowOpen = true;
            }
        }
    }
}
