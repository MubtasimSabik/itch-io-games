using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Every ground attack: combo steps (<see cref="PrepareCombo"/>, re-entering starts the next step) and
    /// standalone moves like the kick (<see cref="PrepareSingle"/>). Plants the feet unless the feel tuning
    /// asks for a gap-closing lunge.
    /// </summary>
    public class AttackState : AttackStateBase
    {
        /// <summary>Index into the combo, or -1 for a standalone attack that doesn't chain.</summary>
        private int step = -1;
        private float lungeSpeed;
        private float lungeTime;
        // Full-combo bonus bookkeeping: did this step connect, and how many earlier steps of the chain did.
        private bool landedThisStep;
        private int earlierStepsLanded;
        private readonly System.Action<DamageInfo> onHitLanded;

        public AttackState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine)
        {
            onHitLanded = _ => landedThisStep = true; // cached so subscribing per step doesn't allocate
        }

        protected override float BonusDamage =>
            step >= 0 && ComboBonus.IsFullComboFinisher(step, Owner.Combo.Length, earlierStepsLanded)
                ? Owner.Feel.FullComboBonusDamage
                : 0f;

        public int Step => step;

        /// <summary>Call before ChangeState so the animator and overlay see the right name.</summary>
        public void PrepareCombo(int comboStep)
        {
            step = Mathf.Clamp(comboStep, 0, Owner.Combo.Length - 1);
            pending = Owner.Combo[step];
        }

        public void PrepareSingle(AttackData attack)
        {
            step = -1;
            pending = attack;
        }

        public override void Enter()
        {
            Owner.Input.AttackPressed.Clear();
            float gap = BeginAttack();
            if (step <= 0) earlierStepsLanded = 0; // a new chain (or a standalone attack)
            landedThisStep = false;
            Owner.Hitbox.HitLanded += onHitLanded;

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

            if (comboWindowOpen && step >= 0 && data.CanChain && step + 1 < Owner.Combo.Length && Owner.WantsAttack)
            {
                if (landedThisStep) earlierStepsLanded++;
                PrepareCombo(step + 1);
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
            Owner.Hitbox.HitLanded -= onHitLanded;
            base.Exit();
        }
    }
}
