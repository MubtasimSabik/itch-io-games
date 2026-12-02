using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Health drops (developer design 2026-12-02): a grunt killed by an on-beat finisher (the last combo hit, on the
    /// beat) drops a health pack; any other kill drops one with the enemy's EnemyTuning.healthPackDropChance (one roll
    /// per death). Enemies opt out via EnemyTuning.dropsHealthPack (off for bosses). Small pool,
    /// made once in Awake.
    /// </summary>
    public class HealthPackSpawner : MonoBehaviour
    {
        [SerializeField] private HealthPack prefab;
        [SerializeField, Min(1)] private int poolSize = 4;
        [SerializeField] private LayerMask ground;

        [Header("Pack")]
        [SerializeField] private float healAmount = 25f;
        [Tooltip("Seconds before an ignored pack disappears.")]
        [SerializeField] private float lifetime = 12f;
        [Tooltip("It blinks for this long before disappearing.")]
        [SerializeField] private float blinkTime = 3f;
        [SerializeField] private Vector2 popVelocity = new Vector2(1.5f, 7f);

        [Header("Sound")]
        [SerializeField] private AudioClip pickupSound;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.8f;

        private HealthPack[] pool;
        private AudioSource audioSource;

        public LayerMask Ground => ground;

        private void Awake()
        {
            pool = new HealthPack[prefab != null ? poolSize : 0];
            for (int i = 0; i < pool.Length; i++) pool[i] = Instantiate(prefab, transform);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            GameEvents.OnHit += OnHit;
            GameEvents.OnEnemyKilled += OnEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnHit -= OnHit;
            GameEvents.OnEnemyKilled -= OnEnemyKilled;
        }

        // The last enemy that already dropped a pack, so one death never drops two (sure drop + chance roll).
        private Transform lastDropper;

        /// <summary>The chance drop: rolled once when an enemy dies, unless its on-beat finisher already dropped one.</summary>
        private void OnEnemyKilled(GameObject enemyObject)
        {
            if (enemyObject == null || enemyObject.transform == lastDropper) return;
            if (!enemyObject.TryGetComponent(out EnemyController enemy) || enemy.Tuning == null || !enemy.Tuning.DropsHealthPack) return;
            if (Random.value >= enemy.Tuning.HealthPackDropChance) return;
            lastDropper = enemyObject.transform;
            Spawn(enemyObject.transform.position + Vector3.up * 1.2f, Random.value < 0.5f ? -1f : 1f);
        }

        private void OnHit(DamageInfo info)
        {
            if (!info.OnBeat || !info.Finisher || info.Blocked || info.Target == null) return;
            var target = info.Target.Owner;
            if (!target.TryGetComponent(out EnemyController enemy) || !enemy.Tuning.DropsHealthPack) return;
            if (!target.TryGetComponent(out Health health) || !health.IsDead) return;
            if (target == lastDropper) return;
            lastDropper = target;
            Spawn(target.position + Vector3.up * 1.2f, info.Attacker != null ? Mathf.Sign(target.position.x - info.Attacker.position.x) : 0f);
        }

        /// <summary>Pops a pack out at <paramref name="position"/>, thrown sideways towards <paramref name="away"/> (-1..1).</summary>
        public void Spawn(Vector3 position, float away) => Spawn(position, away, lifetime, blinkTime);

        /// <summary>As above with its own lifetime (infinity = stays until picked up). Returns the pack, or null if
        /// the pool is empty.</summary>
        public HealthPack Spawn(Vector3 position, float away, float packLifetime, float packBlinkTime)
        {
            foreach (var pack in pool)
            {
                if (pack.IsActive) continue;
                pack.Launch(this, position, new Vector3(away * popVelocity.x, popVelocity.y, 0f), packLifetime, packBlinkTime);
                return pack;
            }
            return null;
        }

        public void OnCollected(HealthPack pack, Health playerHealth)
        {
            playerHealth.Heal(healAmount);
            if (pickupSound != null) audioSource.PlayOneShot(pickupSound, pickupVolume * GameSettings.FxVolume);
        }
    }
}
