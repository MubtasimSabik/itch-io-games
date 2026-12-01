using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Knocks scrap (circuit boards, gears) out of robots: a little on every stagger (any clean hit or a parry
    /// that stuns them), a shower on on-beat hits, so landing on the beat is visibly more destructive.
    /// Pieces land on the floor/platforms, rest <see cref="restTime"/>, then fade over <see cref="fadeTime"/>.
    /// Fully pooled: pieces are made once in Awake and recycled (oldest first when the pool runs dry).
    /// </summary>
    public class ScrapSpawner : MonoBehaviour
    {
        [SerializeField] private ScrapPiece[] prefabs;
        [SerializeField, Min(1)] private int poolSize = 40;

        [Header("Amounts")]
        [Tooltip("Pieces per stagger (normal hit, or the enemy getting parried).")]
        [SerializeField] private int staggerCount = 1;
        [Tooltip("Pieces per on-beat hit (scaled up to this by beat accuracy).")]
        [SerializeField] private int onBeatCount = 5;
        [Tooltip("Pieces when the killing blow is on beat AND part of a combo.")]
        [SerializeField] private int superKillCount = 16;

        [Header("Motion")]
        [SerializeField] private Vector2 sideSpeed = new Vector2(1.5f, 4.5f);
        [SerializeField] private Vector2 upSpeed = new Vector2(4f, 8f);
        [Tooltip("Random spread toward/away from the camera so pieces scatter over the floor's depth.")]
        [SerializeField] private float depthSpeed = 1f;
        [SerializeField] private float spinSpeed = 540f;
        [SerializeField] private float gravity = 22f;
        [SerializeField] private Vector2 scale = new Vector2(0.9f, 1.3f);
        [SerializeField] private LayerMask ground;

        [Header("Lifetime")]
        [SerializeField] private float restTime = 1f;
        [SerializeField] private float fadeTime = 1.5f;

        private ScrapPiece[] pool;
        private int next;

        private void Awake()
        {
            pool = new ScrapPiece[prefabs.Length == 0 ? 0 : poolSize];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = Instantiate(prefabs[i % prefabs.Length], transform);
                pool[i].name = prefabs[i % prefabs.Length].name + "_" + i;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnHit += OnHit;
            GameEvents.OnParry += OnParry;
        }

        private void OnDisable()
        {
            GameEvents.OnHit -= OnHit;
            GameEvents.OnParry -= OnParry;
        }

        private void OnHit(DamageInfo info)
        {
            if (info.Blocked || info.Target == null || info.Target.Owner == null) return;
            if (!info.Target.Owner.TryGetComponent(out EnemyController _)) return;
            int count = info.OnBeat ? Mathf.Max(staggerCount, Mathf.RoundToInt(onBeatCount * Mathf.Max(0.5f, info.BeatAccuracy))) : staggerCount;
            bool superKill = info.OnBeat && info.InCombo
                             && info.Target.Owner.TryGetComponent(out Health health) && health.IsDead;
            if (superKill) count = superKillCount;
            float away = info.Attacker != null ? Mathf.Sign(info.Target.Owner.position.x - info.Attacker.position.x) : 0f;
            Burst(info.Target.Owner.position + Vector3.up * 1.2f, away, count);
        }

        // The player parried an enemy: the enemy is the attacker and gets stunned.
        private void OnParry(DamageInfo info, bool onBeat)
        {
            if (info.Attacker == null || !info.Attacker.TryGetComponent(out EnemyController _)) return;
            float away = info.Target != null && info.Target.Owner != null
                ? Mathf.Sign(info.Attacker.position.x - info.Target.Owner.position.x) : 0f;
            Burst(info.Attacker.position + Vector3.up * 1.2f, away, onBeat ? onBeatCount : staggerCount);
        }

        private void Burst(Vector3 origin, float away, int count)
        {
            for (int i = 0; i < count && pool.Length > 0; i++)
            {
                var piece = TakePiece();
                // Mostly thrown away from the attacker, some straight up or slightly back.
                float side = (away != 0f ? away : (Random.value < 0.5f ? -1f : 1f)) * Random.Range(sideSpeed.x, sideSpeed.y);
                if (Random.value < 0.25f) side *= -0.4f;
                var velocity = new Vector3(side, Random.Range(upSpeed.x, upSpeed.y), Random.Range(-depthSpeed, depthSpeed));
                piece.Launch(origin + Random.insideUnitSphere * 0.2f, velocity, Random.insideUnitSphere * spinSpeed,
                    Random.Range(scale.x, scale.y));
            }
        }

        private ScrapPiece TakePiece()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var candidate = pool[(next + i) % pool.Length];
                if (!candidate.IsIdle) continue;
                next = (next + i + 1) % pool.Length;
                return candidate;
            }
            // Pool exhausted: recycle the next one in order (roughly the oldest).
            var oldest = pool[next];
            oldest.Release();
            next = (next + 1) % pool.Length;
            return oldest;
        }

        private void Update()
        {
            // Scaled time: scrap freezes with everything else during hit-stop, then flies.
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Length; i++)
                if (!pool[i].IsIdle) pool[i].Tick(dt, gravity, ground, restTime, fadeTime);
        }
    }
}
