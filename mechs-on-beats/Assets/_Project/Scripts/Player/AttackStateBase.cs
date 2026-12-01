using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Shared core of every event-driven attack (ground and air): picks the attack, turns toward a target,
    /// and switches the hitbox from animation events written from AttackData. A timing fallback keeps attacks
    /// working (with a warning) if the events were never synced. Subclasses own movement and transitions.
    /// </summary>
    public abstract class AttackStateBase : State<PlayerController>
    {
        private static bool warnedMissingEvents;

        protected AttackData data;
        protected AttackData pending;
        protected int direction;
        protected bool comboWindowOpen;
        /// <summary>Set by the subclass before Enter; passed to the hitbox (1 = the attack's own knockback).</summary>
        protected float knockbackScale = 1f;
        /// <summary>Whether an on-beat hit pushes harder. Off for combo steps that lead into another hit.</summary>
        protected bool beatKnockback = true;
        /// <summary>This hit is a chained combo step (second onward).</summary>
        protected bool inCombo;
        /// <summary>This hit is the combo's last step.</summary>
        protected bool finisher;
        /// <summary>Beat offset of the press that started this attack (NaN = judge when the hit lands).</summary>
        private float pressBeatOffset = float.NaN;
        private bool hitboxEventSeen;
        private bool usingFallback;

        protected AttackStateBase(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        // The animator state name doubles as the FSM label (Attack1, AirPunch, Kick…); it's a cached asset string.
        public override string Name => pending != null ? pending.AnimatorState : "Attack";

        /// <summary>Common Enter work. Returns the horizontal distance to a snap target (0 if none).</summary>
        protected float BeginAttack()
        {
            data = pending;
            // The press that started this attack is the latest one (a buffered combo press counts from when it
            // was pressed, not from when the step begins).
            pressBeatOffset = Owner.Feel.JudgeBeatAtPress ? Owner.Input.LastStrikeBeatOffset : float.NaN;
            comboWindowOpen = false;
            hitboxEventSeen = false;
            usingFallback = false;
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(data.StanceStraighten);

            direction = Owner.HasMoveInput ? (Owner.Input.MoveX > 0f ? 1 : -1) : Owner.Facing;
            float gap = 0f;
            // Free-flow: if an enemy is in range on that side, turn to face it.
            if (Owner.TryFindSnapTarget(direction, out var target))
            {
                float dx = target.x - Owner.Body.position.x;
                direction = dx >= 0f ? 1 : -1;
                gap = Mathf.Abs(dx);
            }
            Owner.SetFacing(direction);
            GameEvents.RaisePlayerAttackStarted(Owner.Body.position);
            return gap;
        }

        public override void Exit()
        {
            Owner.Hitbox.Deactivate();
            if (Owner.Animation != null) Owner.Animation.SetStanceStraighten(0f);
        }

        // ---------- Animation events (via AnimationEventRelay → PlayerController) ----------

        public void HandleHitboxOn()
        {
            hitboxEventSeen = true;
            Owner.Hitbox.Activate(data, direction, knockbackScale, beatKnockback, inCombo, finisher, pressBeatOffset);
        }

        public void HandleHitboxOff() => Owner.Hitbox.Deactivate();

        public void HandleComboWindowOpen() => comboWindowOpen = true;

        /// <summary>
        /// If the clip carries no events (Sync Attack Events not run), drive the same timings from the data
        /// so the game still plays, and say so once.
        /// </summary>
        protected void RunTimingFallback(float t)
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
                Owner.Hitbox.Activate(data, direction, knockbackScale, beatKnockback, inCombo, finisher, pressBeatOffset);
            }
            if (usingFallback)
            {
                if (t >= data.ActiveEndSeconds) Owner.Hitbox.Deactivate();
                if (data.CanChain && t >= FrameTime.ToSeconds(data.ComboWindowFrame)) comboWindowOpen = true;
            }
        }
    }
}
