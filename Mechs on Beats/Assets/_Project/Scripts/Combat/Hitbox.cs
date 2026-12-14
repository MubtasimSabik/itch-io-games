using System;
using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// The attacker's damage volume. Switched on/off by animation events (via the attack state). While on,
    /// it overlap-checks every physics step and hits each hurtbox at most once per activation.
    /// Allocation-free: fixed result buffer and a reused HashSet.
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private FeelTuning feel;
        [Tooltip("Depth of the box along Z; generous so the 2.5D plane never misses.")]
        [SerializeField] private float depth = 3f;
        [Tooltip("Player attacks get the on-beat bonus. Enemy strikes are scheduled on the beat, so they'd always get it: off.")]
        [SerializeField] private bool applyBeatBonus = true;

        private readonly Collider[] results = new Collider[16];
        private readonly HashSet<Hurtbox> alreadyHit = new HashSet<Hurtbox>();

        private AttackData current;
        private float knockbackScale = 1f;
        private bool beatKnockback = true;
        private bool inCombo;
        private bool finisher;
        private float judgedBeatOffset = float.NaN;
        private int facing = 1;

        public bool IsActive { get; private set; }

        // ---- Debug view (HitboxDebugView, F2): live registry and the last swing's box. ----
        public static readonly List<Hitbox> All = new List<Hitbox>();
        public Vector3 LastCenter { get; private set; }
        public Vector3 LastHalfExtents { get; private set; }
        /// <summary>Unscaled time of the last overlap check (the box was live then).</summary>
        public float LastActiveTime { get; private set; } = -10f;
        /// <summary>Targets the current/last swing connected with (hit, blocked or parried).</summary>
        public int LastSwingHits { get; private set; }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>Raised for this attacker only (e.g. air-attack bounce). Global listeners use GameEvents.OnHit.</summary>
        public event Action<DamageInfo> HitLanded;

        /// <param name="knockbackScale">Situational knockback multiplier (e.g. the kick used as a combo step).</param>
        /// <param name="beatKnockback">False for mid-combo hits: on beat they still deal more damage, but don't push
        /// the target further, or the finisher whiffs.</param>
        /// <param name="beatOffset">Beat offset of the button press that started the attack; NaN = judge the beat
        /// when the hit lands.</param>
        public void Activate(AttackData attack, int direction, float knockbackScale = 1f, bool beatKnockback = true,
            bool inCombo = false, bool finisher = false, float beatOffset = float.NaN)
        {
            judgedBeatOffset = beatOffset;
            this.inCombo = inCombo;
            this.finisher = finisher;
            current = attack;
            this.knockbackScale = knockbackScale;
            this.beatKnockback = beatKnockback;
            facing = direction >= 0 ? 1 : -1;
            alreadyHit.Clear();
            LastSwingHits = 0;
            IsActive = true;
            // Check immediately so a hit on the very first active frame isn't delayed to the next physics step.
            Check();
        }

        /// <summary>
        /// If the strike is out, land it now: the owner is being hit in the same instant, so both hits connect (a trade)
        /// instead of the first one cancelling the other.
        /// </summary>
        public void ForceCheck()
        {
            if (IsActive) Check();
        }

        public void Deactivate()
        {
            IsActive = false;
            current = null;
        }

        private void FixedUpdate()
        {
            if (IsActive) Check();
        }

        private void Check()
        {
            if (current == null) return;

            GetBox(out var center, out var halfExtents);
            LastCenter = center;
            LastHalfExtents = halfExtents;
            LastActiveTime = Time.unscaledTime;
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, results, Quaternion.identity, targetMask,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                if (!results[i].TryGetComponent(out Hurtbox target)) continue;
                if (target.Owner == transform || target.Invulnerable) continue;
                if (!alreadyHit.Add(target)) continue;
                LastSwingHits++;
                Deliver(target, center);
                // A hit reaction (e.g. the dive stomp's bounce) can end the attack mid-loop.
                if (!IsActive) break;
            }
        }

        private void Deliver(Hurtbox target, Vector3 boxCenter)
        {
            var clock = applyBeatBonus ? BeatClock.Instance : null;
            float accuracy = 0f;
            bool onBeat = false;
            if (clock != null && clock.IsPlaying && BeatBonus.Enabled)
            {
                float offset = float.IsNaN(judgedBeatOffset) ? clock.OffsetFromNearestBeat() : judgedBeatOffset;
                accuracy = BeatMath.Accuracy(offset, feel.OnBeatFullWindow, feel.OnBeatEdgeWindow);
                onBeat = Mathf.Abs(offset) <= feel.OnBeatFullWindow;
            }

            var info = new DamageInfo
            {
                Attacker = transform,
                Target = target,
                Attack = current,
                Damage = current.Damage * BeatBonus.Scale(feel.OnBeatDamageMultiplier, accuracy),
                Knockback = new Vector2(current.Knockback.x * facing, current.Knockback.y)
                            * (knockbackScale * (beatKnockback ? BeatBonus.Scale(feel.OnBeatKnockbackMultiplier, accuracy) : 1f)),
                HitStop = current.HitStop * BeatBonus.Scale(feel.OnBeatHitStopMultiplier, accuracy),
                ShakeTrauma = current.ShakeTrauma * BeatBonus.Scale(feel.OnBeatShakeMultiplier, accuracy),
                OnBeat = onBeat,
                InCombo = inCombo,
                Finisher = finisher,
                BeatAccuracy = accuracy,
                Point = (boxCenter + target.transform.position + Vector3.up) * 0.5f,
            };

            var result = target.Receive(info);
            switch (result)
            {
                case HitResult.Parried:
                    // Deflected: the attacker eats the stun. Judge the beat for the defender's timing, not ours.
                    bool parryOnBeat = BeatClock.Instance != null && BeatClock.Instance.IsOnBeat();
                    GameEvents.RaiseParry(info, parryOnBeat);
                    if (TryGetComponent(out IParryable attacker)) attacker.OnParried(parryOnBeat);
                    break;
                case HitResult.Blocked:
                    info.Blocked = true;
                    info.HitStop *= 0.5f;
                    info.ShakeTrauma *= 0.4f;
                    HitLanded?.Invoke(info);
                    GameEvents.RaiseHit(info);
                    break;
                default:
                    HitLanded?.Invoke(info);
                    GameEvents.RaiseHit(info);
                    break;
            }
        }

        private void GetBox(out Vector3 center, out Vector3 halfExtents)
        {
            var offset = current.HitboxOffset;
            center = transform.position + new Vector3(offset.x * facing, offset.y, 0f);
            halfExtents = new Vector3(current.HitboxSize.x * 0.5f, current.HitboxSize.y * 0.5f, depth * 0.5f);
        }

        private void OnDrawGizmos()
        {
            if (!IsActive || current == null) return;
            GetBox(out var center, out var half);
            Gizmos.color = new Color(1f, 0.2f, 0.3f, 0.6f);
            Gizmos.DrawWireCube(center, half * 2f);
        }
    }
}
