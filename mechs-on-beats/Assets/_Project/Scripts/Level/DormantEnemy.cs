using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Keeps an enemy switched off (standing in Idle, can't be hurt, no AI, no status icon) until a script calls
    /// <see cref="Wake"/>. The tutorial's Leela waits like this until her lesson; <see cref="Arm"/> makes her hittable
    /// but still passive, and the first hit wakes her. <see cref="SetPaused"/> freezes her AI during dialogue.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class DormantEnemy : MonoBehaviour
    {
        [Tooltip("1 = face right, -1 = face left while dormant.")]
        [SerializeField] private int facing = -1;
        [SerializeField] private Transform visual;

        private EnemyController enemy;

        public bool Dormant { get; private set; } = true;
        public EnemyController Enemy => enemy;
        private bool armed;
        private Animator animator;

        private void Awake()
        {
            enemy = GetComponent<EnemyController>();
            animator = GetComponentInChildren<Animator>();
            enemy.enabled = false;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = true;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(false);
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, facing > 0 ? 90f : -90f, 0f);
        }

        // ---------- Cutscene acting (AI off) ----------

        public Animator Animator => animator;

        /// <summary>Turn the model: 1 = right, -1 = left.</summary>
        public void Face(int direction)
        {
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, direction > 0 ? 90f : -90f, 0f);
        }

        /// <summary>Cross-fade to an animator state by name (Idle, Approach, Chase, Dead, AttackPunch…).</summary>
        public void Play(string state, float blend = 0.15f)
        {
            if (animator != null) animator.CrossFadeInFixedTime(state, blend);
        }

        /// <summary>Hand the body to a cutscene: AI off, physics frozen, moved by script.</summary>
        public void BecomeActor()
        {
            enemy.enabled = false;
            if (enemy.Hitbox != null) enemy.Hitbox.Deactivate();
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = true;
            if (TryGetComponent(out Rigidbody body))
            {
                body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
            }
        }

        /// <summary>Hittable from now on; the first hit that lands wakes her up.</summary>
        public void Arm()
        {
            if (!Dormant || armed) return;
            armed = true;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = false;
            // Her FixedUpdate is off while passive, so the ground check never ran: without it the first hit reads
            // as an airborne hit and launches her.
            enemy.RefreshGround();
            NeonRhythmBrawl.Core.GameEvents.OnHit += OnHit;
        }

        private void OnHit(DamageInfo info)
        {
            if (info.Target == null || info.Target.GetComponentInParent<DormantEnemy>() != this) return;
            Wake();
        }

        private void OnDestroy() => NeonRhythmBrawl.Core.GameEvents.OnHit -= OnHit;

        private System.Collections.IEnumerator AwareAfterStart()
        {
            yield return null;
            enemy.BecomeAware();
        }

        /// <summary>Freeze (true) or resume her AI once awake, e.g. while the tutorial talks.</summary>
        public void SetPaused(bool paused)
        {
            if (Dormant) return;
            enemy.enabled = !paused;
            if (paused && enemy.Hitbox != null) enemy.Hitbox.Deactivate();
        }

        public void Wake()
        {
            NeonRhythmBrawl.Core.GameEvents.OnHit -= OnHit;
            if (!Dormant) return;
            Dormant = false;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = false;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(true);
            enemy.enabled = true;
            // Enabling runs the controller's Start() for the first time, which resets it to an unaware patrol and
            // forgot the hit that woke it (it took a second punch to fight back). Re-mark it aware once Start ran.
            StartCoroutine(AwareAfterStart());
        }
    }
}
