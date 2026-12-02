using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Every ground attack: combo steps (<see cref="PrepareCombo"/>, re-entering starts the next step) and
    /// standalone moves like the kick (<see cref="PrepareSingle"/>). The kick also branches the combo: pressed in
    /// Attack1's window it plays as step 2 (<see cref="PrepareComboKick"/>), and a punch from there goes to Attack3. Plants the feet unless the feel tuning
    /// asks for a gap-closing lunge.
    /// </summary>
    public class AttackState : AttackStateBase
    {
        /// <summary>Index into the combo, or -1 for a standalone attack that doesn't chain.</summary>
        private int step = -1;
        private float lungeSpeed;
        private float lungeTime;

        public AttackState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public int Step => step;

        /// <summary>Call before ChangeState so the animator and overlay see the right name.</summary>
        public void PrepareCombo(int comboStep)
        {
            step = Mathf.Clamp(comboStep, 0, Owner.Combo.Length - 1);
            pending = Owner.Combo[step];
            knockbackScale = 1f;
            beatKnockback = IsFinisherStep(step);
            inCombo = step >= 1;
            finisher = IsFinisherStep(step);
        }

        // Only the last combo step may push harder on beat; earlier steps must keep the enemy in reach.
        private bool IsFinisherStep(int comboStep) => comboStep >= Owner.Combo.Length - 1;

        /// <summary>The kick in place of combo step <paramref name="comboStep"/>; chains on like that step.</summary>
        public void PrepareComboKick(int comboStep)
        {
            step = Mathf.Clamp(comboStep, 0, Owner.Combo.Length - 1);
            pending = Owner.Kick;
            knockbackScale = Owner.Feel.ComboKickKnockbackScale;
            beatKnockback = IsFinisherStep(step);
            inCombo = true;
            finisher = IsFinisherStep(step);
        }

        public void PrepareSingle(AttackData attack)
        {
            step = -1;
            pending = attack;
            knockbackScale = 1f;
            beatKnockback = true;
            inCombo = false;
            finisher = false;
        }

        public override void Enter()
        {
            Owner.Input.AttackPressed.Clear();
            Owner.Input.KickPressed.Clear();
            float gap = BeginAttack();

            float distance = data.LungeDistance;
            if (gap > 0f && Owner.Feel.SnapClosesGap) distance = Mathf.Max(0f, gap - Owner.Feel.SnapStopDistance);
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

            if (comboWindowOpen && step >= 0 && data.CanChain && step + 1 < Owner.Combo.Length)
            {
                if (Owner.WantsAttack)
                {
                    Owner.SpendStamina(Owner.PunchCost);
                    PrepareCombo(step + 1);
                    Machine.ChangeState(this);
                    return;
                }
                if (step + 1 == Owner.KickComboStep && Owner.WantsKick)
                {
                    Owner.SpendStamina(Owner.KickCost);
                    PrepareComboKick(step + 1);
                    Machine.ChangeState(this);
                    return;
                }
            }

            if (t >= data.TotalSeconds)
            {
                // A late press shortly after this step still continues the combo (see PlayerController.StartCombo).
                if (step >= 0 && data.CanChain && step + 1 < Owner.Combo.Length) Owner.OpenComboGrace(step + 1);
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
    }
}
