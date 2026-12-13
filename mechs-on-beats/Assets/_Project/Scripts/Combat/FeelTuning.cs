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

        [Header("Combo")]
        [Tooltip("Knockback multiplier when the kick is used as a combo step (Attack1 → Kick → Attack3). The " +
                 "standalone kick sends enemies too far for the uppercut to reach.")]
        [SerializeField] private float comboKickKnockbackScale = 0.2f;
        [Tooltip("After a combo step finishes, the next press still continues the combo for this long (on top of " +
                 "the window during the attack).")]
        [SerializeField] private float comboGraceTime = 0.3f;

        [Header("Enemy status icons (shared by every enemy; tinted with its HUD colour)")]
        [SerializeField] private Texture2D spottedIcon;
        [SerializeField] private Texture2D lostIcon;
        [SerializeField] private Texture2D fightingIcon;
        [SerializeField] private Texture2D lowHealthIcon;
        [Tooltip("Shown (spinning) while an enemy is staggered (developer 2026-12-02: on the indicator, not floating stars).")]
        [SerializeField] private Texture2D stunnedIcon;
        [Tooltip("Kruft's stun icon (the same spinning star over his head while in hitstun, developer 2026-12-13): tint, " +
                 "height above his feet and size.")]
        [SerializeField] private Color playerStunColor = new Color(0f, 0.94f, 1f);
        [SerializeField] private float playerStunHeight = 2.3f;
        [SerializeField] private float playerStunScale = 0.6f;
        [Tooltip("How long the ! shows after an enemy spots the player, before the fighting icon.")]
        [SerializeField] private float spottedIconTime = 1f;
        [Tooltip("How long the ? shows after an enemy loses the player.")]
        [SerializeField] private float lostIconTime = 1.5f;
        [Tooltip("At or below this share of max health a fighting enemy shows the gear icon.")]
        [SerializeField, Range(0f, 1f)] private float lowHealthFraction = 0.3f;

        [Header("Killing blows")]
        [Tooltip("Death launch (x away from the attacker, y up) when the kill is on beat OR part of a combo.")]
        [SerializeField] private Vector2 killLaunch = new Vector2(9f, 7f);
        [Tooltip("Death launch when the kill is on beat AND part of a combo: sent flying.")]
        [SerializeField] private Vector2 superKillLaunch = new Vector2(11f, 6.5f);

        [Header("Free-flow targeting")]
        [Tooltip("Off: attacks only turn you toward the nearest enemy. On: they also lunge to close the gap.")]
        [SerializeField] private bool snapClosesGap = false;
        [SerializeField] private float snapRange = 4.5f;
        [SerializeField] private float snapMaxVertical = 1.5f;
        [Tooltip("Lunge stops this far from the target's centre.")]
        [SerializeField] private float snapStopDistance = 1.0f;

        [Header("On-beat judgment (player attacks)")]
        [Tooltip("Judge the beat when the attack button is pressed (on: press on the beat, the hit may land a few " +
                 "frames later and still counts) instead of when the hit connects.")]
        [SerializeField] private bool judgeBeatAtPress = true;
        [Tooltip("Presses within ±this many seconds of a beat get the full on-beat bonus.")]
        [SerializeField] private float onBeatFullWindow = 0.12f;
        [Tooltip("The bonus fades linearly to nothing at ±this many seconds.")]
        [SerializeField] private float onBeatEdgeWindow = 0.2f;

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
        [SerializeField] private float parryWindow = 0.25f;
        [Tooltip("Guard (L) released within this many seconds counts as a tap: the parry swing plays.")]
        [SerializeField] private float guardTapTime = 0.15f;
        [Tooltip("Damage taken while blocking, as a fraction.")]
        [SerializeField, Range(0f, 1f)] private float blockDamageMultiplier = 0.2f;
        [Tooltip("Pushback speed when a hit is blocked.")]
        [SerializeField] private float blockPushback = 3f;
        [Tooltip("How long a parried attacker is stunned.")]
        [SerializeField] private float parryStun = 0.8f;
        [Tooltip("Speed the parried attacker is pushed back with (enemies).")]
        [SerializeField] private float parryKnockback = 7f;
        [Tooltip("Stun multiplier when the parry lands on the beat.")]
        [SerializeField] private float onBeatParryStunMultiplier = 1.75f;
        [SerializeField] private float parryHitStop = 0.12f;
        [SerializeField, Range(0f, 1f)] private float parryShake = 0.35f;
        [Tooltip("Hip height while guarding (parry and block), player and enemies: 0 = the clip's crouch, " +
                 "1 = full standing height. Feet stay planted.")]
        [SerializeField, Range(0f, 1f)] private float guardStanceStraighten = 1f;
        [Tooltip("Parry swing (Attack 2 backhand clip, arms only): normalized slice start..end. Rebuild animators after changing.")]
        [SerializeField, Range(0f, 1f)] private float parryClipStart = 0f;
        [SerializeField, Range(0f, 1f)] private float parryClipEnd = 1f;
        [Tooltip("Parry swing length on screen, seconds (the slice is stretched/squeezed to fit). Rebuild animators after changing.")]
        [SerializeField] private float parryDuration = 0.43f;

        [Header("Juice")]
        [SerializeField] private float hitFlashDuration = 0.08f;
        [SerializeField] private float slowMoScale = 0.25f;

        public float AttackBufferTime => attackBufferTime;
        public float ComboKickKnockbackScale => comboKickKnockbackScale;
        public float ComboGraceTime => comboGraceTime;
        [Header("Stamina (developer design 2026-12-02; balance after testing)")]
        [SerializeField] private float maxStamina = 70f;
        [Tooltip("Each punch: the combo's punches, air punch, uppercut.")]
        [SerializeField] private float punchStaminaCost = 15f;
        [Tooltip("Each kick: standalone, combo kick, flying kick, dive stomp.")]
        [SerializeField] private float kickStaminaCost = 10f;
        [SerializeField] private float jumpStaminaCost = 5f;
        [Tooltip("Each hit blocked while guarding (a parry is free). Guarding needs at least this much; with less, a hit breaks through.")]
        [SerializeField] private float blockStaminaCost = 1f;
        [Tooltip("Stamina given back for each successful parry (developer 2026-12-03).")]
        [SerializeField] private float parryStaminaGain = 5f;
        [Tooltip("Stamina per second while standing, walking or running.")]
        [SerializeField] private float staminaRegen = 3f;
        [Tooltip("Seconds after spending before it starts refilling.")]
        [SerializeField] private float staminaRegenDelay = 0.5f;

        public float MaxStamina => maxStamina;
        public float PunchStaminaCost => punchStaminaCost;
        public float KickStaminaCost => kickStaminaCost;
        public float JumpStaminaCost => jumpStaminaCost;
        public float BlockStaminaCost => blockStaminaCost;
        public float ParryStaminaGain => parryStaminaGain;
        public float StaminaRegen => staminaRegen;
        public float StaminaRegenDelay => staminaRegenDelay;

        public Texture2D SpottedIcon => spottedIcon;
        public Texture2D LostIcon => lostIcon;
        public Texture2D FightingIcon => fightingIcon;
        public Texture2D LowHealthIcon => lowHealthIcon;
        public Texture2D StunnedIcon => stunnedIcon;
        public Color PlayerStunColor => playerStunColor;
        public float PlayerStunHeight => playerStunHeight;
        public float PlayerStunScale => playerStunScale;
        public float SpottedIconTime => spottedIconTime;
        public float LostIconTime => lostIconTime;
        public float LowHealthFraction => lowHealthFraction;
        public Vector2 KillLaunch => killLaunch;
        public Vector2 SuperKillLaunch => superKillLaunch;
        public bool SnapClosesGap => snapClosesGap;
        public float SnapRange => snapRange;
        public float SnapMaxVertical => snapMaxVertical;
        public float SnapStopDistance => snapStopDistance;
        public bool JudgeBeatAtPress => judgeBeatAtPress;
        public float OnBeatFullWindow => onBeatFullWindow;
        public float OnBeatEdgeWindow => onBeatEdgeWindow;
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
        public float GuardTapTime => guardTapTime;
        public float BlockDamageMultiplier => blockDamageMultiplier;
        public float BlockPushback => blockPushback;
        public float ParryStun => parryStun;
        public float ParryKnockback => parryKnockback;
        public float OnBeatParryStunMultiplier => onBeatParryStunMultiplier;
        public float ParryHitStop => parryHitStop;
        public float ParryShake => parryShake;
        public float ParryClipStart => parryClipStart;
        public float ParryClipEnd => parryClipEnd;
        public float ParryDuration => parryDuration;
        public float GuardStanceStraighten => guardStanceStraighten;
        public float HitFlashDuration => hitFlashDuration;
        public float SlowMoScale => slowMoScale;
    }
}
