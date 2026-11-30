using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>Global combat feel: buffering, targeting, on-beat bonuses and juice strength.</summary>
    [CreateAssetMenu(menuName = "NRB/Feel Tuning", fileName = "FeelTuning")]
    public class FeelTuning : ScriptableObject
    {
        [Header("Input")]
        [Tooltip("An attack pressed this long before the combo window opens still chains.")]
        [SerializeField] private float attackBufferTime = 0.15f;

        [Header("Free-flow targeting")]
        [Tooltip("Off: attacks only turn you toward the nearest enemy. On: they also lunge to close the gap.")]
        [SerializeField] private bool snapClosesGap = false;
        [SerializeField] private float snapRange = 4.5f;
        [SerializeField] private float snapMaxVertical = 1.5f;
        [Tooltip("Lunge stops this far from the target's centre.")]
        [SerializeField] private float snapStopDistance = 1.0f;

        [Header("On-beat bonus (scaled by BeatAccuracy)")]
        [SerializeField] private float onBeatDamageMultiplier = 1.5f;
        [SerializeField] private float onBeatHitStopMultiplier = 1.6f;
        [SerializeField] private float onBeatKnockbackMultiplier = 1.25f;
        [SerializeField] private float onBeatShakeMultiplier = 1.6f;

        [Header("Air attacks")]
        [Tooltip("Gravity multiplier through the active frames of the first air attack per airtime (hang time).")]
        [SerializeField, Range(0f, 1f)] private float airAttackGravityScale = 0.3f;
        [Tooltip("EXPERIMENTAL dive stomp: downward speed.")]
        [SerializeField] private float diveSpeed = 24f;
        [Tooltip("EXPERIMENTAL dive stomp: upward speed after connecting.")]
        [SerializeField] private float diveBounceVelocity = 14f;

        [Header("Player getting hit")]
        [SerializeField] private float playerHitstun = 0.35f;
        [Tooltip("Invulnerable this long after being hit, so a crowd can't chain-stun you.")]
        [SerializeField] private float playerInvulnerability = 0.9f;

        [Header("Block / parry (player and enemies)")]
        [Tooltip("The first moments of a guard parry instead of block.")]
        [SerializeField] private float parryWindow = 0.15f;
        [Tooltip("Damage taken while blocking, as a fraction.")]
        [SerializeField, Range(0f, 1f)] private float blockDamageMultiplier = 0.2f;
        [Tooltip("Pushback speed when a hit is blocked.")]
        [SerializeField] private float blockPushback = 3f;
        [Tooltip("How long a parried attacker is stunned.")]
        [SerializeField] private float parryStun = 0.8f;
        [Tooltip("Stun multiplier when the parry lands on the beat.")]
        [SerializeField] private float onBeatParryStunMultiplier = 1.75f;
        [SerializeField] private float parryHitStop = 0.12f;
        [SerializeField, Range(0f, 1f)] private float parryShake = 0.35f;
        [Tooltip("Hip height while guarding (parry and block), player and enemies: 0 = the clip's crouch, " +
                 "1 = full standing height. Feet stay planted.")]
        [SerializeField, Range(0f, 1f)] private float guardStanceStraighten = 1f;
        [Tooltip("Parry A (Attack 3 / uppercut clip, arms only): normalized slice start..end. Rebuild animators after changing.")]
        [SerializeField, Range(0f, 1f)] private float parryAStart = 0.55f;
        [SerializeField, Range(0f, 1f)] private float parryAEnd = 1f;
        [Tooltip("Parry B (Attack 2 / backhand clip, arms only): normalized slice start..end. Rebuild animators after changing.")]
        [SerializeField, Range(0f, 1f)] private float parryBStart = 0.35f;
        [SerializeField, Range(0f, 1f)] private float parryBEnd = 0.8f;
        [Tooltip("Parry A swing length on screen, seconds (its slice is stretched/squeezed to fit). Rebuild animators after changing.")]
        [SerializeField] private float parryADuration = 0.3f;
        [Tooltip("Parry B swing length on screen, seconds. 0.43 = 70% of the speed A's 0.3 s timing gave it.")]
        [SerializeField] private float parryBDuration = 0.43f;

        [Header("Juice")]
        [SerializeField] private float hitFlashDuration = 0.08f;
        [SerializeField] private float slowMoScale = 0.25f;

        public float AttackBufferTime => attackBufferTime;
        public bool SnapClosesGap => snapClosesGap;
        public float SnapRange => snapRange;
        public float SnapMaxVertical => snapMaxVertical;
        public float SnapStopDistance => snapStopDistance;
        public float OnBeatDamageMultiplier => onBeatDamageMultiplier;
        public float OnBeatHitStopMultiplier => onBeatHitStopMultiplier;
        public float OnBeatKnockbackMultiplier => onBeatKnockbackMultiplier;
        public float OnBeatShakeMultiplier => onBeatShakeMultiplier;
        public float AirAttackGravityScale => airAttackGravityScale;
        public float DiveSpeed => diveSpeed;
        public float DiveBounceVelocity => diveBounceVelocity;
        public float PlayerHitstun => playerHitstun;
        public float PlayerInvulnerability => playerInvulnerability;
        public float ParryWindow => parryWindow;
        public float BlockDamageMultiplier => blockDamageMultiplier;
        public float BlockPushback => blockPushback;
        public float ParryStun => parryStun;
        public float OnBeatParryStunMultiplier => onBeatParryStunMultiplier;
        public float ParryHitStop => parryHitStop;
        public float ParryShake => parryShake;
        /// <summary>Normalized clip slice for parry variant 0 (A) or 1 (B).</summary>
        public void GetParrySlice(int variant, out float start, out float end)
        {
            start = variant == 0 ? parryAStart : parryBStart;
            end = variant == 0 ? parryAEnd : parryBEnd;
        }
        /// <summary>On-screen length of parry variant 0 (A) or 1 (B).</summary>
        public float GetParryDuration(int variant) => variant == 0 ? parryADuration : parryBDuration;
        public float GuardStanceStraighten => guardStanceStraighten;
        public float HitFlashDuration => hitFlashDuration;
        public float SlowMoScale => slowMoScale;
    }
}
