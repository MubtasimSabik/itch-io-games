using System.Collections;
using System.Collections.Generic;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.FX;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Stage 4's final fight (developer design 2026-12-02). Phase 1: Leela fights Kruft on the foundry floor with Mackie
    /// caged on a lift in the right corner. When her health drops below <see cref="retreatBelow"/> she breaks off:
    /// controls lock, she runs to the lift and rides it up (Mackie's cage beside her) to the top right corner at the
    /// back, while the three tiers crash down into place. Level 1's four stage 1 grunts ride their tier down; level 2's
    /// stage 2 grunts drop in once level 1 is cleared, the top's stage 3 grunts once level 2 is. Kruft climbs and fights them while she watches, out of reach.
    /// Once every tier grunt is down she leaps onto the top tier with <see cref="escorts"/>
    /// (two of her stage 3 grunts) and <see cref="returnHealth"/> health. Her fight (the director's last Encounter)
    /// clears when she and the escorts are beaten.
    /// The AI is switched off while a character is moved by script here (kinematic, can't be hurt).
    /// </summary>
    public class LeelaFinale : Cutscene
    {
        [Header("Leela")]
        [SerializeField] private EnemyController leela;
        [Tooltip("She retreats when her health drops below this (her tuning's max health is phase 1's).")]
        [SerializeField] private float retreatBelow = 250f;
        [Tooltip("Her health when she comes back down to fight. 0 = fully healed (her tuning's max; developer 2026-12-02).")]
        [SerializeField] private float returnHealth;
        [SerializeField] private float runSpeed = 7f;
        [Tooltip("Longest wait for her to get up (from a knockdown or stagger) before the retreat starts anyway.")]
        [SerializeField] private float settleTimeout = 4f;
        [Tooltip("Before she runs for the lift (\"*Huff Huff*\" / \"I need a break..\").")]
        [SerializeField] private DialogueSequence retreatLines;
        [Tooltip("Up on the lift before she leaps back down (\"Alright! I have healed enough!\" ...).")]
        [SerializeField] private DialogueSequence returnLines;

        [Header("Lift and cage")]
        [Tooltip("The lift's top surface; Leela and the escorts stand on it (it sits behind the play plane).")]
        [SerializeField] private Transform lift;
        [SerializeField] private float liftTopY = 14.6f;
        [SerializeField] private float liftTime = 3.2f;
        [Tooltip("Mackie's cage (a child of the lift: it rides up beside her).")]
        [SerializeField] private Transform cage;
        [Tooltip("Where on the lift (x from its centre) she stands, beside the cage.")]
        [SerializeField] private float leelaOnLift = -1.1f;

        [Header("Tiers")]
        [Tooltip("Level 1, level 2, top: built in place, hidden above the hall until they crash down.")]
        [SerializeField] private Transform[] tiers = new Transform[0];
        [SerializeField] private float dropHeight = 24f;
        [SerializeField] private float dropTime = 0.8f;
        [SerializeField] private float dropStagger = 0.5f;
        [SerializeField] private float landShake = 0.45f;
        [SerializeField] private AudioClip landSound;
        [Tooltip("The camera looks here (zoomed out by Drop Shot Pull Back) while the tiers come down.")]
        [SerializeField] private Transform dropFocus;
        [SerializeField] private float dropShotPullBack = 18f;

        [Header("Tier waves")]
        [Tooltip("Level 1's grunts ride their tier down; each higher level's grunts drop in only once every grunt on the " +
                 "level below is down (developer 2026-12-02), from this high above their spots.")]
        [SerializeField] private float waveDropHeight = 7f;
        [SerializeField] private float waveFallTime = 0.5f;
        [Tooltip("Seconds between one grunt of a wave and the next landing.")]
        [SerializeField] private float waveStagger = 0.3f;
        [Tooltip("Pause after a level is cleared before the next wave drops.")]
        [SerializeField] private float waveDelay = 1f;

        [Header("Her return")]
        [Tooltip("Grunts that wait on the lift with her and leap down with her (switched off until she's up there).")]
        [SerializeField] private EnemyController[] escorts = new EnemyController[0];
        [Tooltip("x from the lift's centre where each escort waits.")]
        [SerializeField] private float[] escortsOnLift = { -2.2f, 2.0f };
        [SerializeField] private Vector3 leelaLanding = new Vector3(56f, 13.2f, 0f);
        [SerializeField] private Vector3[] escortLandings = { new Vector3(52f, 13.2f, 0f), new Vector3(59f, 13.2f, 0f) };
        [SerializeField] private float leapTime = 0.9f;
        [SerializeField] private float leapApex = 2.5f;
        [SerializeField] private float returnDelay = 1.2f;

        private readonly List<EnemyController> tierEnemies = new List<EnemyController>();
        private readonly List<List<EnemyController>> waves = new List<List<EnemyController>>();
        private readonly Dictionary<EnemyController, Vector3> spots = new Dictionary<EnemyController, Vector3>();
        private Level.Encounter[] tierFights;
        private GameObject[] tierSteps;
        private Vector3[] tierHome;
        private Health leelaHealth;
        private bool retreating;

        protected override bool LocksAtStart => false;

        private void Awake()
        {
            tierHome = new Vector3[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] == null) continue;
                var wave = new List<EnemyController>(tiers[i].GetComponentsInChildren<EnemyController>(true));
                foreach (var enemy in wave) spots[enemy] = enemy.transform.position; // where it stands once landed
                foreach (var enemy in wave) enemy.StaysOnLevel = true;
                waves.Add(wave);
                tierEnemies.AddRange(wave);
                tierHome[i] = tiers[i].position;
                tiers[i].position = tierHome[i] + Vector3.up * dropHeight;
                tiers[i].gameObject.SetActive(false);
            }
            foreach (var escort in escorts)
                if (escort != null) escort.gameObject.SetActive(false);

            // Each level's fight locks it (gates: end walls + a solid floor) only once Kruft stands on it; the step up
            // to a level shows only when the level below is cleared (developer 2026-12-02: no leaving a level mid-fight).
            tierFights = new Level.Encounter[tiers.Length];
            tierSteps = new GameObject[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] == null) continue;
                tierFights[i] = tiers[i].GetComponentInChildren<Level.Encounter>(true);
                var step = tiers[i].Find("Step_Up");
                tierSteps[i] = step != null ? step.gameObject : null;
                if (i > 0) ShowStep(i, false);
            }
        }

        private void ShowStep(int tier, bool on)
        {
            if (tierSteps[tier] != null) tierSteps[tier].SetActive(on);
            var lamp = tiers[tier].Find("PointLight");
            if (lamp != null) lamp.gameObject.SetActive(on);
        }

        /// <summary>Starts a level's fight (closing it in) once Kruft is standing on it.</summary>
        private IEnumerator LockLevels()
        {
            while (true)
            {
                for (int i = 0; i < tierFights.Length; i++)
                {
                    var fight = tierFights[i];
                    if (fight == null || fight.Started || !player.IsGrounded) continue;
                    var area = fight.GetComponent<Collider>().bounds;
                    Vector3 p = player.transform.position;
                    if (Mathf.Abs(p.y - area.min.y) < 0.35f && p.x > area.min.x && p.x < area.max.x) fight.Begin();
                }
                yield return null;
            }
        }

        // Played by her health, not on load.
        protected override void Start()
        {
            if (leela == null) return;
            leelaHealth = leela.GetComponent<Health>();
            if (leelaHealth != null) leelaHealth.Changed += OnLeelaHealth;
        }

        private void OnDestroy()
        {
            if (leelaHealth != null) leelaHealth.Changed -= OnLeelaHealth;
        }

        private void OnLeelaHealth(float current, float max)
        {
            if (retreating || current <= 0f || current >= retreatBelow) return;
            retreating = true;
            leelaHealth.Changed -= OnLeelaHealth;
            // Untouchable from this hit on, while she gets her footing back.
            if (leela.Hurtbox != null) leela.Hurtbox.Invulnerable = true;
            Play();
        }

        protected override IEnumerator Run()
        {
            yield return Retreat();
            // Kruft climbs and fights; she watches. Each level's grunts come once the level below is cleared.
            StartCoroutine(LockLevels());
            for (int i = 1; i < waves.Count; i++)
            {
                while (!AllDown(waves[i - 1])) yield return null;
                yield return Wait(waveDelay);
                ShowStep(i, true);
                yield return DropWave(waves[i]);
            }
            while (!TiersBeaten()) yield return null;
            // The top level stays closed for her last round and the ending (developer 2026-12-02: she and her escorts
            // landed near its open end and got knocked off). Its fight just cleared and opened the gates this frame.
            var top = tierFights.Length > 0 ? tierFights[tierFights.Length - 1] : null;
            if (top != null) top.HoldGates(true);
            yield return Return();
        }

        // ---------- Phase 1 → 2: the retreat ----------

        private IEnumerator Retreat()
        {
            // Let her finish whatever she's doing first (developer 2026-12-02: she glitched). Cutting a move off
            // broke her: taken over mid-knockdown she froze lying down then snapped upright, and the story hold
            // stopping her mid-leap-stomp left the leap half done (it restores her collision only when it lands).
            // So no new attack starts (she's untouchable too), and she's taken over once she's back on her feet
            // just walking: her leap, kick, stagger or knockdown plays out with its own animation.
            leela.NextAttackTime = Time.time + 60f;
            // This runs from inside the hit that took her below the line (her health changed before the hit's
            // reaction was applied). Checking her state right away saw her still walking, took her over, and the
            // knockdown applied after froze her lying down until the last round (developer's screenshot 2026-12-02).
            // So wait a frame for the reaction to land, then for her to be standing and walking two frames running.
            yield return null;
            int freeFrames = 0;
            for (float t = 0f; t < settleTimeout && freeFrames < 2; t += Time.deltaTime)
            {
                // Untouchable throughout (leaving a knockdown makes her hittable again).
                if (leela.Hurtbox != null) leela.Hurtbox.Invulnerable = true;
                var state = leela.Machine.CurrentState;
                bool free = state == leela.Approach || state == leela.Patrol;
                freeFrames = free && leela.IsGrounded ? freeFrames + 1 : 0;
                yield return null;
            }
            StoryLock.Acquire(); // nobody else attacks from here (released once the cutscene holds the player)
            yield return Wait(0.25f);
            Act(leela);
            Play(leela, "Idle");
            // Fallback if she never landed in time: set her down on the floor by script.
            Vector3 at = leela.transform.position;
            if (leela.GroundBelow(at.x, at.y + 0.5f, 30f, out float floorY) && at.y > floorY + 0.02f)
            {
                Vector3 down = new Vector3(at.x, floorY, 0f);
                float fall = Mathf.Clamp(Mathf.Sqrt((at.y - floorY) / 15f), 0.12f, 0.6f);
                for (float t = 0f; t < fall; t += Time.deltaTime)
                {
                    float k = t / fall;
                    Place(leela, Vector3.Lerp(at, down, k * k));
                    yield return null;
                }
                Place(leela, down);
            }
            else Place(leela, new Vector3(at.x, at.y, 0f));
            while (!player.IsGrounded) yield return null;
            LockPlayer();
            StoryLock.Release(); // the cutscene's own lock holds them from here
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Retarget(leela.transform);
            Play(leela, "Idle");
            Face(leela, player.transform.position.x >= leela.transform.position.x ? 1 : -1);
            yield return Wait(0.3f);
            yield return Say(retreatLines);

            // Run to the lift on the play plane, then step back onto it.
            Vector3 onLift = lift.position + new Vector3(leelaOnLift, 0f, 0f);
            Face(leela, onLift.x >= leela.transform.position.x ? 1 : -1);
            PlayFirst(leela, "Chase", "Approach");
            yield return MoveTo(leela, new Vector3(onLift.x, leela.transform.position.y, 0f), runSpeed);
            yield return MoveTo(leela, onLift, runSpeed * 0.5f);
            Play(leela, "Idle");
            Face(leela, -1);
            yield return Wait(0.4f);

            // Up she goes while the tiers come down.
            foreach (var tier in tiers)
                if (tier != null) tier.gameObject.SetActive(true);
            // Only level 1's grunts ride down; the others wait (switched off) for their wave.
            for (int i = 0; i < waves.Count; i++)
                foreach (var enemy in waves[i])
                {
                    if (i == 0) Act(enemy);
                    else enemy.gameObject.SetActive(false);
                }
            if (cam != null)
            {
                cam.Retarget(dropFocus);
                cam.SetShot(-dropShotPullBack, Vector2.zero);
            }
            var drop = StartCoroutine(DropTiers());
            yield return RideLift();
            yield return drop;

            PlaceEscortsOnLift(); // they were waiting up there

            yield return Wait(0.6f);
            if (waves.Count > 0)
                foreach (var enemy in waves[0]) Release(enemy);
            yield return null;
            if (cam != null)
            {
                cam.Retarget(player.transform);
                cam.SetShot(0f, Vector2.zero);
            }
            ReleasePlayer();
        }

        private void PlaceEscortsOnLift()
        {
            for (int i = 0; i < escorts.Length; i++)
            {
                var escort = escorts[i];
                if (escort == null) continue;
                escort.gameObject.SetActive(true);
                Act(escort);
                float x = i < escortsOnLift.Length ? escortsOnLift[i] : 0f;
                Place(escort, lift.position + new Vector3(x, 0f, 0f));
                Face(escort, -1);
                Play(escort, "Idle");
            }
        }

        // ---------- Debug skip (editor + development builds) ----------

        private bool skipped;

        /// <summary>Offered until the finale starts (not during her intro talk or any other scene).</summary>
        private bool CanSkip => Debug.isDebugBuild && !skipped && !retreating && !Playing && !StoryLock.Active && leela != null;

        private void Update()
        {
            if (!CanSkip) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame) SkipToLastRound();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!CanSkip) return;
            if (GUI.Button(new Rect(Screen.width - 290, 10, 280, 34), "SKIP TO LEELA'S LAST ROUND (F5)")) SkipToLastRound();
        }
#endif

        /// <summary>
        /// Jumps to her return (developer 2026-12-02, for testing the last round): her fight started and the music
        /// switched as if her intro had played, the tower down with every tier grunt gone, her and her escorts up on the
        /// lift, Kruft on the top level (locked in), then her "Alright! I have healed enough!" scene plays.
        /// </summary>
        public void SkipToLastRound()
        {
            if (!CanSkip) return;
            skipped = true;
            retreating = true;
            if (leelaHealth != null) leelaHealth.Changed -= OnLeelaHealth;
            StartCoroutine(SkipRoutine());
        }

        private IEnumerator SkipRoutine()
        {
            // Her intro, as if it had played.
            BossIntroCutscene intro = null;
            foreach (var candidate in FindObjectsByType<BossIntroCutscene>(FindObjectsSortMode.None))
                if (candidate.Boss != null && candidate.Boss.Enemy == leela) intro = candidate;
            if (intro != null)
            {
                intro.enabled = false;
                if (intro.FightSong != null && BeatClock.Instance != null) BeatClock.Instance.PlaySong(intro.FightSong);
            }
            var dormant = leela.GetComponent<Level.DormantEnemy>();
            if (dormant != null && dormant.Dormant) dormant.Wake();
            var fight = intro != null ? intro.Fight : null;
            if (fight != null && !fight.Started) fight.Begin();
            // Let her controller run its first Start before taking her over (it would reset her later otherwise).
            yield return null;
            yield return null;
            Act(leela);

            // The tower down, every tier grunt gone, the steps out.
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] == null) continue;
                tiers[i].gameObject.SetActive(true);
                tiers[i].position = tierHome[i];
                ShowStep(i, true);
            }
            foreach (var enemy in tierEnemies)
                if (enemy != null) enemy.gameObject.SetActive(false);
            tierEnemies.Clear();
            foreach (var wave in waves) wave.Clear();

            // Her and the escorts up on the lift (the cage rides it).
            lift.position = new Vector3(lift.position.x, liftTopY, lift.position.z);
            Place(leela, lift.position + new Vector3(leelaOnLift, 0f, 0f));
            Face(leela, -1);
            Play(leela, "Idle");
            PlaceEscortsOnLift();

            // Kruft on the top level, locked in.
            var top = tierFights.Length > 0 ? tierFights[tierFights.Length - 1] : null;
            if (top != null)
            {
                top.HoldGates(true);
                var area = top.GetComponent<Collider>().bounds;
                var spot = new Vector3(area.center.x - 4f, area.min.y + 0.1f, 0f);
                player.Body.linearVelocity = Vector3.zero;
                player.Body.position = spot;
                player.transform.position = spot;
            }
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Retarget(player.transform);
            yield return null;
            PlayFrom(Return());
        }

        private IEnumerator RideLift()
        {
            Vector3 from = lift.position;
            Vector3 to = new Vector3(from.x, liftTopY, from.z);
            Vector3 standOffset = leela.transform.position - from;
            for (float t = 0f; t < liftTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / liftTime);
                lift.position = Vector3.Lerp(from, to, k);
                Place(leela, lift.position + standOffset);
                yield return null;
            }
            lift.position = to;
            Place(leela, to + standOffset);
        }

        private IEnumerator DropTiers()
        {
            // Lowest first, so a tier never falls through one that has already landed.
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] != null) StartCoroutine(DropTier(tiers[i], tierHome[i]));
                yield return Wait(dropStagger);
            }
            yield return Wait(dropTime);
        }

        private IEnumerator DropTier(Transform tier, Vector3 home)
        {
            Vector3 from = home + Vector3.up * dropHeight;
            for (float t = 0f; t < dropTime; t += Time.deltaTime)
            {
                float k = t / dropTime;
                tier.position = Vector3.Lerp(from, home, k * k); // accelerating, like a fall
                yield return null;
            }
            tier.position = home;
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(landShake);
            if (landSound != null) AudioSource.PlayClipAtPoint(landSound, home, Core.GameSettings.FxVolume);
        }

        /// <summary>A wave drops in: each grunt falls (scripted, so it can't pass through the thin tier) onto its spot.</summary>
        private IEnumerator DropWave(List<EnemyController> wave)
        {
            foreach (var enemy in wave)
            {
                if (enemy == null) continue;
                StartCoroutine(DropIn(enemy, spots[enemy]));
                yield return Wait(waveStagger);
            }
            yield return Wait(waveFallTime);
        }

        private IEnumerator DropIn(EnemyController enemy, Vector3 spot)
        {
            enemy.gameObject.SetActive(true);
            Act(enemy);
            Face(enemy, player.transform.position.x >= spot.x ? 1 : -1);
            Play(enemy, "Jump");
            Vector3 from = spot + Vector3.up * waveDropHeight;
            for (float t = 0f; t < waveFallTime; t += Time.deltaTime)
            {
                float k = t / waveFallTime;
                Place(enemy, Vector3.Lerp(from, spot, k * k));
                yield return null;
            }
            Place(enemy, spot);
            Play(enemy, "Idle");
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(0.15f);
            yield return null;
            Release(enemy);
        }

        private static bool AllDown(List<EnemyController> wave)
        {
            foreach (var enemy in wave)
                if (enemy != null && !enemy.IsDead) return false;
            return true;
        }

        private bool TiersBeaten()
        {
            foreach (var enemy in tierEnemies)
                if (enemy != null && !enemy.IsDead) return false;
            return true;
        }

        // ---------- Phase 2: she comes back down ----------

        private IEnumerator Return()
        {
            yield return Wait(returnDelay);
            while (!player.IsGrounded) yield return null;
            LockPlayer();
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Retarget(leela.transform);
            yield return Wait(0.5f);
            yield return Say(returnLines);

            if (leelaHealth != null) leelaHealth.SetMax(returnHealth > 0f ? returnHealth : leela.Tuning.MaxHealth);
            yield return Wait(0.4f);

            var leaps = new List<Coroutine> { StartCoroutine(Leap(leela, leelaLanding)) };
            for (int i = 0; i < escorts.Length; i++)
            {
                if (escorts[i] == null) continue;
                yield return Wait(0.2f);
                Vector3 land = i < escortLandings.Length ? escortLandings[i] : leelaLanding;
                leaps.Add(StartCoroutine(Leap(escorts[i], land)));
            }
            foreach (var leap in leaps) yield return leap;

            Release(leela);
            foreach (var escort in escorts) Release(escort);
            yield return null;
            if (cam != null) cam.Retarget(player.transform);
            yield return Wait(0.3f);
            ReleasePlayer();
        }

        private IEnumerator Leap(EnemyController enemy, Vector3 land)
        {
            Vector3 from = enemy.transform.position;
            Face(enemy, land.x >= from.x ? 1 : -1);
            Play(enemy, "Jump");
            for (float t = 0f; t < leapTime; t += Time.deltaTime)
            {
                float k = t / leapTime;
                Vector3 p = Vector3.Lerp(from, land, k);
                p.y += 4f * leapApex * k * (1f - k);
                Place(enemy, p);
                yield return null;
            }
            Place(enemy, land);
            Play(enemy, "Idle");
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(0.25f);
        }

        // ---------- Acting: AI off, moved by script ----------

        private static void Act(EnemyController enemy)
        {
            if (enemy == null) return;
            enemy.enabled = false;
            if (enemy.Hitbox != null) enemy.Hitbox.Deactivate();
            if (enemy.Hurtbox != null) enemy.Hurtbox.Invulnerable = true;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(false);
            if (enemy.Body != null)
            {
                enemy.Body.linearVelocity = Vector3.zero;
                enemy.Body.isKinematic = true;
                // Interpolation would keep writing the body's last physics pose back onto the transform, so a grunt
                // riding a dropping tier stayed hovering up where the tier started, then fell from there straight
                // through the thin tier floors when released.
                enemy.Body.interpolation = RigidbodyInterpolation.None;
            }
        }

        /// <summary>
        /// Hands the body back to its AI. One that has fought before (Leela) goes straight back at Kruft; a fresh one
        /// runs its first Start (an unaware patrol on its tier), and an escort is made aware once that has run.
        /// </summary>
        private void Release(EnemyController enemy)
        {
            if (enemy == null || enemy.IsDead) return;
            if (enemy.Body != null)
            {
                Physics.SyncTransforms();
                enemy.Body.position = enemy.transform.position;
                enemy.Body.isKinematic = false;
                enemy.Body.linearVelocity = Vector3.zero;
                enemy.Body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            if (enemy.Hurtbox != null) enemy.Hurtbox.Invulnerable = false;
            if (enemy.Telegraph != null) enemy.Telegraph.gameObject.SetActive(enemy.Tuning == null || enemy.Tuning.ShowStatusIcon);
            enemy.enabled = true;
            // Her last round is on the top level: she and her escorts never leave it.
            if (enemy == leela || System.Array.IndexOf(escorts, enemy) >= 0) enemy.StaysOnLevel = true;
            if (enemy == leela)
            {
                enemy.NextAttackTime = Time.time; // undo the retreat's hold on her attacks
                enemy.ResumeFighting();
            }
            else if (System.Array.IndexOf(escorts, enemy) >= 0) StartCoroutine(AwareAfterStart(enemy));
        }

        private static IEnumerator AwareAfterStart(EnemyController enemy)
        {
            yield return null;
            enemy.BecomeAware();
        }

        private static void Place(EnemyController enemy, Vector3 position)
        {
            enemy.transform.position = position;
            if (enemy.Body != null) enemy.Body.position = position;
        }

        private static IEnumerator MoveTo(EnemyController enemy, Vector3 target, float speed)
        {
            while ((enemy.transform.position - target).sqrMagnitude > 0.0004f)
            {
                Place(enemy, Vector3.MoveTowards(enemy.transform.position, target, speed * Time.deltaTime));
                yield return null;
            }
        }



        private static void Face(EnemyController enemy, int direction)
        {
            enemy.SetFacing(direction);
            var visual = enemy.transform.Find("Visual");
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, direction > 0 ? 90f : -90f, 0f);
        }

        private static void Play(EnemyController enemy, string state)
        {
            var animator = enemy.GetComponentInChildren<Animator>();
            if (animator != null && animator.HasState(0, Animator.StringToHash(state)))
                animator.CrossFadeInFixedTime(state, 0.15f);
        }

        private static void PlayFirst(EnemyController enemy, string state, string fallback)
        {
            var animator = enemy.GetComponentInChildren<Animator>();
            if (animator == null) return;
            // With the AI off nothing sets the walk's speed: it could sit at 0 (frozen legs while she slides).
            foreach (var parameter in animator.parameters)
                if (parameter.name == "LocomotionSpeed") animator.SetFloat("LocomotionSpeed", 1.6f);
            Play(enemy, animator.HasState(0, Animator.StringToHash(state)) ? state : fallback);
        }
    }
}
