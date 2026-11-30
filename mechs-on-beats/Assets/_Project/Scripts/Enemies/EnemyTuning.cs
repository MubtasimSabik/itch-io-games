using NeonRhythmBrawl.Combat;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>Everything about how one enemy type moves, attacks and reacts. Editable in Play mode.</summary>
    [CreateAssetMenu(menuName = "NRB/Enemy Tuning", fileName = "EnemyTuning")]
    public class EnemyTuning : ScriptableObject
    {
        [Header("Stats")]
        [SerializeField] private float maxHealth = 60f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float gravity = 40f;
        [Tooltip("Swing when the player is within this horizontal distance.")]
        [SerializeField] private float attackRange = 1.8f;
        [Tooltip("Enemies without an attack token hover at about this distance.")]
        [SerializeField] private float holdDistance = 4f;
        [Tooltip("Ignore the player if they're more than this far above/below (e.g. up on a platform).")]
        [SerializeField] private float maxVerticalReach = 1.5f;

        [Header("Attack (beat-synced)")]
        [SerializeField] private AttackData attack;
        [Tooltip("Minimum telegraph length in seconds; the strike lands on the first beat at least this far away.")]
        [SerializeField] private float minWindup = 0.45f;
        [Tooltip("Telegraph length when the music isn't playing.")]
        [SerializeField] private float fallbackWindup = 0.6f;
        [Tooltip("Where in the punch clip (0..1) the fist connects. The wind-up plays up to here, the strike from here.")]
        [SerializeField, Range(0.05f, 0.95f)] private float impactNormalized = 0.45f;
        [Tooltip("Set by the prefab builder from the punch clip.")]
        [SerializeField] private float attackClipLength = 1f;
        [SerializeField] private float attackCooldown = 1.2f;

        [Header("Reactions")]
        [SerializeField] private float staggerTime = 0.4f;
        [Tooltip("Hits whose upward knockback is at least this launch the enemy into KnockedDown (juggle-able).")]
        [SerializeField] private float launchThreshold = 6f;
        [SerializeField] private float getUpTime = 0.8f;
        [SerializeField] private float deathLinger = 1.5f;

        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float Acceleration => acceleration;
        public float Gravity => gravity;
        public float AttackRange => attackRange;
        public float HoldDistance => holdDistance;
        public float MaxVerticalReach => maxVerticalReach;
        public AttackData Attack => attack;
        public float MinWindup => minWindup;
        public float FallbackWindup => fallbackWindup;
        public float ImpactNormalized => impactNormalized;
        public float AttackClipLength => attackClipLength;
        public float AttackCooldown => attackCooldown;
        public float StaggerTime => staggerTime;
        public float LaunchThreshold => launchThreshold;
        public float GetUpTime => getUpTime;
        public float DeathLinger => deathLinger;

#if UNITY_EDITOR
        public void EditorSetAttack(AttackData data, float clipLength)
        {
            attack = data;
            attackClipLength = clipLength;
        }
#endif
    }
}
