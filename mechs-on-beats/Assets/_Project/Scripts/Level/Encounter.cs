using System;
using System.Collections;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// A stage fight. Its enemies patrol their spot in the level (they can spot the player and come for him on their
    /// own); when the player walks into this trigger the gates close (blocking both ways), the camera locks to the
    /// arena and every enemy still standing turns on him. With <see cref="enemiesWaitHidden"/> they instead stay
    /// switched off until then and come in one after another (an ambush: drop them in from above). When every one is
    /// dead the gates open, the camera is freed and <see cref="Cleared"/> fires.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Encounter : MonoBehaviour
    {
        [Tooltip("Enemies in this fight. Any enemy placed under this object counts too, listed or not.")]
        [SerializeField] private EnemyController[] enemies = Array.Empty<EnemyController>();
        [Tooltip("Walls switched on during the fight (Ground layer, so they stop the player and enemies alike).")]
        [SerializeField] private GameObject[] gates = Array.Empty<GameObject>();
        [Tooltip("Start the fight when the player walks into the trigger. Off: only a script starts it (a boss intro calls Begin after its talk).")]
        [SerializeField] private bool beginOnEnter = true;
        [Tooltip("Off: the enemies patrol the level from the start. On: they stay switched off until the fight starts, then come in (an ambush).")]
        [SerializeField] private bool enemiesWaitHidden;
        [Tooltip("Ambush only: seconds between enemies coming in, so they don't all land at once.")]
        [SerializeField] private float enemyInterval = 0.6f;

        [Header("Camera")]
        [SerializeField] private bool lockCamera = true;
        [Tooltip("World X the view stays inside during the fight. It's stretched automatically to take in the gates and the trigger area, so these only need setting to show MORE than that.")]
        [SerializeField] private float cameraMinX;
        [SerializeField] private float cameraMaxX;

        public bool Started { get; private set; }
        public bool IsCleared { get; private set; }
        /// <summary>The fight is on (started, not yet won).</summary>
        public bool Fighting => Started && !IsCleared;
        /// <summary>The arena's sides (the camera lock range).</summary>
        public float ArenaMinX => cameraMinX;
        public float ArenaMaxX => cameraMaxX;
        public event Action Began;
        public event Action Cleared;

        private bool allIn;
        private CameraFollow cameraFollow;
        private float savedMinX, savedMaxX;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            // Every enemy placed under this fight counts, listed or not (developer 2026-12-02: added grunts by
            // dropping them in; the fight must not clear while they're standing).
            var placed = GetComponentsInChildren<EnemyController>(true);
            if (placed.Length > 0)
            {
                var all = new System.Collections.Generic.List<EnemyController>(enemies);
                foreach (var enemy in placed)
                    if (!all.Contains(enemy)) all.Add(enemy);
                enemies = all.ToArray();
            }
            if (enemiesWaitHidden)
                foreach (var enemy in enemies)
                    if (enemy != null) enemy.gameObject.SetActive(false);
            SetGates(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Started || !beginOnEnter) return;
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PlayerController _)) return;
            Begin();
        }

        /// <summary>Starts the fight (the trigger does this; scripts may too).</summary>
        public void Begin()
        {
            if (Started) return;
            Started = true;
            if (!enemiesWaitHidden && AllDead())
            {
                // Already beaten (they came out to him): nothing to lock in.
                allIn = true;
                Clear();
                return;
            }
            SetGates(true);
            if (lockCamera)
            {
                var cam = Camera.main;
                cameraFollow = cam != null ? cam.GetComponent<CameraFollow>() : null;
                if (cameraFollow != null)
                {
                    savedMinX = cameraFollow.ArenaMinX;
                    savedMaxX = cameraFollow.ArenaMaxX;
                    GetLockRange(out float lockMin, out float lockMax);
                    cameraFollow.SetArenaX(lockMin, lockMax);
                }
            }
            Began?.Invoke();
            StartCoroutine(BringIn());
        }

        private IEnumerator BringIn()
        {
            if (!enemiesWaitHidden)
            {
                foreach (var enemy in enemies)
                    if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.IsDead) enemy.BecomeAware();
                allIn = true;
                yield break;
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null) continue;
                enemy.gameObject.SetActive(true);
                // The controller's first Start() resets it to an unaware patrol, so wake it the frame after.
                yield return null;
                enemy.BecomeAware();
                if (i < enemies.Length - 1 && enemyInterval > 0f) yield return new WaitForSeconds(enemyInterval);
            }
            allIn = true;
        }

        private void Update()
        {
            if (!Started || IsCleared || !allIn) return;
            if (AllDead()) Clear();
        }

        private bool AllDead()
        {
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] != null && !enemies[i].IsDead) return false;
            return true;
        }

        private void Clear()
        {
            IsCleared = true;
            SetGates(false);
            if (cameraFollow != null) cameraFollow.SetArenaX(savedMinX, savedMaxX);
            Cleared?.Invoke();
        }

        /// <summary>
        /// The camera lock: Camera Min/Max X stretched to take in the gates and this fight's trigger area, so moving a
        /// gate or widening the trigger in the editor never leaves part of the fight off-screen (developer 2026-12-02:
        /// fight 1's gate moved from 42 to 56 while the lock stayed at 42).
        /// </summary>
        public void GetLockRange(out float min, out float max)
        {
            min = cameraMinX;
            max = cameraMaxX;
            foreach (var gate in gates)
            {
                if (gate == null) continue;
                float x = gate.transform.position.x;
                min = Mathf.Min(min, x);
                max = Mathf.Max(max, x);
            }
            if (TryGetComponent(out Collider trigger))
            {
                var b = trigger.bounds;
                min = Mathf.Min(min, b.min.x);
                max = Mathf.Max(max, b.max.x);
            }
        }

        /// <summary>Closes (or opens) this fight's gates by script, whatever its state (Stage 4 keeps the top level
        /// closed after its grunts are down, for Leela's last round).</summary>
        public void HoldGates(bool closed) => SetGates(closed);

        private void SetGates(bool on)
        {
            foreach (var gate in gates)
                if (gate != null) gate.SetActive(on);
        }

        private void OnDrawGizmos()
        {
            if (!lockCamera) return;
            // The lock the camera will actually use (stretched to the gates and trigger).
            GetLockRange(out float min, out float max);
            Gizmos.color = new Color(1f, 0.17f, 0.84f, 0.6f);
            Vector3 p = transform.position;
            Gizmos.DrawLine(new Vector3(min, p.y - 3f, 0f), new Vector3(min, p.y + 8f, 0f));
            Gizmos.DrawLine(new Vector3(max, p.y - 3f, 0f), new Vector3(max, p.y + 8f, 0f));
        }
    }
}
