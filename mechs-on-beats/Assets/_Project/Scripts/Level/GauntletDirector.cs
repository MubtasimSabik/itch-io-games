using System.Collections;
using System.Collections.Generic;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Runs Gauntlet mode: the <see cref="GauntletRun"/>'s rounds in order, each a few
    /// grunt waves then a boss wave. Enemies drop in from the sides, at most <see cref="maxAlive"/> at a time (the rest
    /// join as others fall), and come straight at Kruft. Between waves a short breather and a WAVE card; after each boss
    /// a health pack that also refills stamina, the platforms change to the next round's layout and the next round's
    /// music starts. Dying asks TRY AGAIN? (the StageDirector's retry prompt) and a retry starts the run from round 1. The
    /// highest wave reached is saved (<see cref="GameProgress"/>). Clearing the last round returns to the main menu.
    /// </summary>
    public class GauntletDirector : MonoBehaviour
    {
        [SerializeField] private GauntletRun run;
        [SerializeField] private PlayerController player;
        [SerializeField] private TutorialPrompt prompt;
        [SerializeField] private HealthPackSpawner packs;
        [Tooltip("One platform layout per round (only the current one is switched on).")]
        [SerializeField] private GameObject[] layouts = new GameObject[0];
        [Tooltip("Where enemies drop in from (alternating).")]
        [SerializeField] private Transform[] spawnPoints = new Transform[0];

        [Header("Pacing")]
        [SerializeField, Min(1)] private int maxAlive = 4;
        [Tooltip("Seconds between enemies of a wave dropping in.")]
        [SerializeField] private float spawnInterval = 0.7f;
        [Tooltip("Breather between waves.")]
        [SerializeField] private float waveBreak = 3f;
        [Tooltip("Pause after a boss before the next round (time to grab the pack).")]
        [SerializeField] private float roundBreak = 5f;
        [SerializeField] private float cardTime = 1.8f;
        [Tooltip("Where the health pack appears after a boss.")]
        [SerializeField] private Vector3 packSpot = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float layoutShake = 0.5f;
        [SerializeField] private string clearScene = "MainMenu";

        private readonly List<EnemyController> spawned = new List<EnemyController>();
        private readonly EnemyPool pool = new EnemyPool();
        private int nextSpawnPoint;
        private int currentRound;
        private bool usedSkip; // a skipped run never counts as a best

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (packs == null) packs = FindFirstObjectByType<HealthPackSpawner>();
            if (run == null || run.Rounds.Length == 0)
            {
                Debug.LogWarning("[Gauntlet] No GauntletRun assigned.", this);
                return;
            }
            // Dying asks TRY AGAIN? (no death line) and a retry starts the whole run over.
            var director = FindFirstObjectByType<StageDirector>();
            if (director != null) director.RetryPrompt = true;
            StartCoroutine(Run(0, false));
        }

        private IEnumerator Run(int startRound, bool skipped)
        {
            currentRound = startRound;
            SetLayout(startRound, skipped);
            PlayMusic(startRound);
            // Let the StageDirector's arrival finish (title card, landing).
            yield return new WaitForSeconds(0.5f);
            while (player.Input.Allowed == PlayerControls.None || !player.IsGrounded) yield return null;

            if (!skipped && startRound == 0 && GameProgress.BestGauntletWave > 0)
                yield return Card("BEST: WAVE " + GameProgress.BestGauntletWave);

            for (int r = startRound; r < run.Rounds.Length; r++)
            {
                currentRound = r;
                if (r != startRound)
                {
                    SetLayout(r, true);
                    PlayMusic(r);
                }
                var prewarm = StartCoroutine(Prewarm(run.Rounds[r]));
                yield return Card("ROUND " + (r + 1));
                StopCoroutine(prewarm); // whatever isn't ready yet is made on demand

                var round = run.Rounds[r];
                int waveNumber = run.FirstWaveNumber(r);
                for (int w = 0; w < round.waves.Length; w++, waveNumber++)
                {
                    var wave = round.waves[w];
                    if (!usedSkip) GameProgress.RecordGauntletWave(waveNumber);
                    yield return Card(wave.boss ? "BOSS" : "WAVE " + waveNumber);
                    yield return SpawnWave(wave);
                    while (AliveCount() > 0) yield return null;
                    if (w < round.waves.Length - 1) yield return new WaitForSeconds(waveBreak);
                }

                if (r < run.Rounds.Length - 1)
                {
                    // Boss down: a pack that also refills stamina, then on to the next round.
                    var pack = packs != null ? packs.Spawn(packSpot, 0f, float.PositiveInfinity, 0f) : null;
                    if (pack != null) pack.RefillsStamina = true;
                    yield return Card("ROUND CLEAR");
                    yield return new WaitForSeconds(roundBreak);
                    ClearBodies();
                }
            }

            if (!usedSkip) GameProgress.RecordGauntletWave(run.FirstWaveNumber(run.Rounds.Length) - 1);
            if (prompt != null) prompt.Show("GAUNTLET CLEAR");
            yield return new WaitForSeconds(4f);
            SceneTransition.Go(clearScene);
        }

        // ---------- Debug skip (editor + development builds) ----------

        private void Update()
        {
            if (!Debug.isDebugBuild || run == null) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame) SkipToNextRound();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!Debug.isDebugBuild || run == null) return;
            if (GUI.Button(new Rect(Screen.width - 230, 10, 220, 34), "NEXT ROUND (F5)")) SkipToNextRound();
        }
#endif

        /// <summary>
        /// Clears the field and starts the next round (its layout and music), wrapping after the last, for
        /// checking every layout. Not saved as the best wave.
        /// </summary>
        public void SkipToNextRound()
        {
            usedSkip = true;
            StopAllCoroutines();
            ClearBodies();
            if (prompt != null) prompt.Hide();
            int next = (currentRound + 1) % run.Rounds.Length;
            PlayMusic(next);
            StartCoroutine(Run(next, true));
        }

        private IEnumerator SpawnWave(GauntletRun.Wave wave)
        {
            foreach (var group in wave.enemies)
            {
                if (group == null || group.prefab == null) continue;
                for (int i = 0; i < group.count; i++)
                {
                    while (AliveCount() >= maxAlive) yield return null;
                    Spawn(group.prefab);
                    yield return new WaitForSeconds(spawnInterval);
                }
            }
        }

        private void Spawn(GameObject prefab)
        {
            Vector3 at = spawnPoints.Length > 0
                ? spawnPoints[nextSpawnPoint++ % spawnPoints.Length].position
                : new Vector3(Random.Range(-15f, 15f), 8f, 0f);
            var enemy = pool.Get(prefab, at);
            if (enemy == null) return;
            enemy.NeverLosesTarget = true; // fully aggro: comes for him wherever he is
            if (!spawned.Contains(enemy)) spawned.Add(enemy); // a reused one is already listed (dead)
            StartCoroutine(AwareAfterStart(enemy));
        }

        /// <summary>
        /// Makes the round's enemies ahead of time, one per frame (during the ROUND card), so a wave never instantiates
        /// a mech mid-fight: per prefab, as many as can be on the field at once, plus one when more follow (a fallen one
        /// lies there for a moment before it can be reused).
        /// </summary>
        private IEnumerator Prewarm(GauntletRun.Round round)
        {
            foreach (var wave in round.waves)
            {
                if (wave == null) continue;
                foreach (var group in wave.enemies)
                {
                    if (group == null || group.prefab == null) continue;
                    int target = Mathf.Min(group.count, maxAlive + 1);
                    while (pool.PrewarmOne(group.prefab, target)) yield return null;
                }
            }
        }

        // The controller's first Start resets it to an unaware patrol: mark it aware the frame after.
        private static IEnumerator AwareAfterStart(EnemyController enemy)
        {
            yield return null;
            if (enemy != null && !enemy.IsDead) enemy.BecomeAware();
        }

        private int AliveCount()
        {
            int alive = 0;
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] == null) { spawned.RemoveAt(i); continue; }
                if (!spawned[i].IsDead) alive++;
            }
            return alive;
        }

        /// <summary>Clears the beaten enemies (bosses' bodies stay down until the round changes): back into the pool.</summary>
        private void ClearBodies()
        {
            pool.ReleaseAll();
            spawned.Clear();
        }

        private void SetLayout(int round, bool shake)
        {
            if (layouts.Length == 0) return;
            int index = Mathf.Min(round, layouts.Length - 1);
            for (int i = 0; i < layouts.Length; i++)
                if (layouts[i] != null) layouts[i].SetActive(i == index);
            if (shake && ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(layoutShake);
        }

        private void PlayMusic(int round)
        {
            var map = run.Rounds[round].music;
            var clock = BeatClock.Instance;
            if (map == null || clock == null || clock.Map == map) return;
            clock.PlaySong(map);
        }

        private IEnumerator Card(string text)
        {
            if (prompt == null) yield break;
            prompt.Show(text);
            yield return new WaitForSeconds(cardTime);
            prompt.Hide();
            yield return new WaitForSeconds(0.3f);
        }
    }
}
