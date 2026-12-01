using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Keeps an enemy switched off (standing in Idle, can't be hurt, no AI, no status icon) until a script calls
    /// <see cref="Wake"/>. The tutorial's Leela waits like this until her lesson.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class DormantEnemy : MonoBehaviour
    {
        [Tooltip("1 = face right, -1 = face left while dormant.")]
        [SerializeField] private int facing = -1;
        [SerializeField] private Transform visual;

        private EnemyController enemy;

        public bool Dormant { get; private set; } = true;

        private void Awake()
        {
            enemy = GetComponent<EnemyController>();
            enemy.enabled = false;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = true;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(false);
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, facing > 0 ? 90f : -90f, 0f);
        }

        public void Wake()
        {
            if (!Dormant) return;
            Dormant = false;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.Invulnerable = false;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(true);
            enemy.enabled = true;
        }
    }
}
