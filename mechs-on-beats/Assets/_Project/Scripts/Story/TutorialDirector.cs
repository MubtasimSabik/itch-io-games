using System.Collections;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Runs the tutorial's lessons after the intro (developer script 2026-12-02). Each lesson unlocks only the
    /// controls it teaches, shows a prompt at the top of the screen and waits for the player to do it on the bag;
    /// short dialogue scenes (controls locked) sit between lessons.
    /// 1. A/D: walk to the bag.  2. J/K: land a punch and a kick.  3. Kruft feels it's weak, Mackie points at the beat:
    /// the beat ring appears and on-beat hits start counting.  4. Land an on-beat hit.  5. Combo J-J-J.
    /// 6. Combo J-K-J: the bag breaks and drops a medpack; Kruft walks into it and the health bar appears.
    /// 7. The bots move to the old mech (Leela, dormant); she wakes when Kruft's first hit lands and kicks back (weak).
    /// 8. Block (hold L) a few kicks.  9. Parry (tap L on her kick), which knocks her back.
    /// Leela and Kruft can't die in the tutorial. Jump and run stay locked (jump attacks are kept in the game but not
    /// taught).
    /// </summary>
    public class TutorialDirector : Cutscene
    {
        [Tooltip("Starts when this finishes (the intro). Empty = starts with the scene.")]
        [SerializeField] private Cutscene after;
        [SerializeField] private TutorialPrompt prompt;
        [SerializeField] private PunchingBag bag;

        [Header("HUD")]
        [Tooltip("Hidden for the tutorial.")]
        [SerializeField] private GameObject healthBar;
        [Tooltip("Hidden until Mackie points at it.")]
        [SerializeField] private GameObject beatHud;
        [SerializeField] private float beatHudFadeTime = 0.6f;

        [Header("1. Move to the bag")]
        [TextArea] [SerializeField] private string movePrompt = "<color=#00F0FF>A</color>  <color=#00F0FF>D</color>  to move around";
        [Tooltip("The player is 'at the bag' when this close to it, on its left.")]
        [SerializeField] private float bagReach = 2.4f;
        [SerializeField] private DialogueSequence atTheBag;

        [Header("2. Punch and kick")]
        [TextArea] [SerializeField] private string attackPrompt = "Press <color=#00F0FF>J</color> to punch, <color=#00F0FF>K</color> to kick";
        [Tooltip("Kruft isn't impressed; ends on Mackie suggesting the beat.")]
        [SerializeField] private DialogueSequence feelsWeak;
        [Tooltip("Said as the beat ring appears.")]
        [SerializeField] private DialogueSequence syncAbove;

        [Header("3. On the beat")]
        [Tooltip("Empty = no prompt (the dialogue says it).")]
        [TextArea] [SerializeField] private string onBeatPrompt = "Hit the bag <color=#7FD8FF>on the beat</color>";
        [SerializeField] private DialogueSequence firstOnBeat;

        [Header("4. Combos")]
        [TextArea] [SerializeField] private string comboJJJPrompt = "<color=#00F0FF>J</color> - <color=#00F0FF>J</color> - <color=#00F0FF>J</color>";
        [SerializeField] private DialogueSequence tryJKJ;
        [TextArea] [SerializeField] private string comboJKJPrompt = "<color=#00F0FF>J</color> - <color=#00F0FF>K</color> - <color=#00F0FF>J</color>";

        [Header("5. The bag breaks")]
        [SerializeField] private HealthPackSpawner healthPacks;
        [SerializeField] private float afterBreakPause = 1.2f;

        [Header("6. The medpack")]
        [Tooltip("Chez: Eeeek! Mackie: too hard. Kruft: my old medpack.")]
        [SerializeField] private DialogueSequence afterBreak;
        [Tooltip("Kruft's walk speed into the medpack.")]
        [SerializeField] private float walkSpeed = 3f;
        [SerializeField] private float healthBarFadeTime = 0.6f;

        [Header("7. The old mech")]
        [SerializeField] private DormantEnemy leela;
        [SerializeField] private FriendBot flyingBot;
        [SerializeField] private FriendBot leggyBot;
        [Tooltip("Mackie's spot at the mech (only X is used), like at the bag: behind it.")]
        [SerializeField] private Transform mackieMechMark;
        [Tooltip("Chez's spot at the mech (only X is used), like at the bag: in front of it.")]
        [SerializeField] private Transform chezMechMark;
        [SerializeField] private float mackieSpeed = 4f;
        [SerializeField] private float chezSpeed = 6f;
        [SerializeField] private DialogueSequence oldMech;
        [Tooltip("Shown while walking up to the mech. Empty = none.")]
        [TextArea] [SerializeField] private string mechPrompt = "";

        [Header("8. Block")]
        [SerializeField] private DialogueSequence canBlock;
        [TextArea] [SerializeField] private string blockPrompt = "Press and hold <color=#00F0FF>L</color> to block";
        [SerializeField, Min(1)] private int blocksNeeded = 2;

        [Header("9. Parry")]
        [SerializeField] private DialogueSequence parryCall;
        [TextArea] [SerializeField] private string parryPrompt = "Tap <color=#00F0FF>L</color> at the exact time of the enemy's attack to parry";
        [Tooltip("Successful parries before the mech goes down.")]
        [SerializeField, Min(1)] private int parriesNeeded = 2;

        [Header("10. The kidnapping, then jump")]
        [SerializeField] private KidnapCutscene kidnap;
        [Tooltip("Shown after the kidnapping until Kruft makes it across the chasm. Empty = none.")]
        [TextArea] [SerializeField] private string jumpPrompt = "Press <color=#00F0FF>Space</color> to jump";
        [Tooltip("Kruft is across once his X passes this (the ledge's near edge).")]
        [SerializeField] private float ledgeX = 9.6f;
        [Tooltip("The chasm's respawn trigger: a miss brings up the run lessons.")]
        [SerializeField] private FallRespawn chasmRespawn;
        [Tooltip("After a miss: run back for a run-up.")]
        [TextArea] [SerializeField] private string runBackPrompt = "Double tap <color=#00F0FF>A</color> to run back";
        [Tooltip("Once running back: run at it and jump.")]
        [TextArea] [SerializeField] private string runJumpPrompt = "Double tap <color=#00F0FF>D</color> to get a running jump";

        [Header("11. Off to Stage 1")]
        [Tooltip("Kruft, across the chasm: the mechs took his butler; time for a beatdown.")]
        [SerializeField] private DialogueSequence beatdown;
        [Tooltip("Where Kruft walks to before hopping down (the far floor's end, past the blown-out wall).")]
        [SerializeField] private float dropEdgeX = 10.4f;
        [SerializeField] private Vector2 dropLeap = new Vector2(2.5f, 7f);

        protected override bool LocksAtStart => false;

        // Lesson progress, fed by the bag's hits.
        private bool landedPunch, landedKick, landedOnBeat, comboJJJ, comboJKJ;
        // Lesson progress against the mech, fed by GameEvents.
        private bool hurtByMech;
        private int parries;
        private int blocks;
        private readonly string[] chain = new string[3];
        private int chainLength;

        protected override void Start()
        {
            // Nothing responds until a lesson unlocks it; the HUD starts hidden.
            if (player != null) player.Input.Allowed = PlayerControls.None;
            // Stamina starts in Stage 1 (developer 2026-12-02): none in the tutorial, no bar.
            if (player != null) player.UsesStamina = false;
            BeatBonus.Enabled = false;
            if (healthBar != null) healthBar.SetActive(false);
            if (beatHud != null) beatHud.SetActive(false);
            if (bag != null) bag.Hit += OnBagHit;
            GameEvents.OnHit += OnAnyHit;
            GameEvents.OnParry += OnAnyParry;
            // Nobody dies in the tutorial: Leela is a training dummy, and Kruft has nowhere to respawn.
            if (player != null && player.Health != null) player.Health.CannotDie = true;
            if (leela != null && leela.TryGetComponent(out Health leelaHealth)) leelaHealth.CannotDie = true;

            if (after != null) after.Finished += Play;
            else base.Start();
        }

        private void OnDestroy()
        {
            if (after != null) after.Finished -= Play;
            if (bag != null) bag.Hit -= OnBagHit;
            GameEvents.OnHit -= OnAnyHit;
            GameEvents.OnParry -= OnAnyParry;
            BeatBonus.Enabled = true;
        }

        protected override IEnumerator Run()
        {
            // 1. Walk over to the bag.
            Allow(PlayerControls.Move);
            prompt.Show(movePrompt);
            while (!AtBag()) yield return null;
            prompt.Hide();
            yield return Talk(atTheBag);

            // 2. Punch and kick.
            Allow(PlayerControls.Move | PlayerControls.Punch | PlayerControls.Kick);
            landedPunch = landedKick = false;
            prompt.Show(attackPrompt);
            while (!(landedPunch && landedKick)) yield return null;
            prompt.Hide();

            // 3. "Doesn't feel right": the beat ring appears with Mackie's last line, and on-beat hits start to count.
            LockPlayer("Idle");
            yield return Say(feelsWeak, ZePose);
            StartCoroutine(RevealBeatHud());
            BeatBonus.Enabled = true;
            yield return Say(syncAbove, ZePose);
            ReleasePlayer();

            landedOnBeat = false;
            if (!string.IsNullOrEmpty(onBeatPrompt)) prompt.Show(onBeatPrompt);
            while (!landedOnBeat) yield return null;
            prompt.Hide();
            yield return Talk(firstOnBeat);

            // 4. Combos: J-J-J, then J-K-J, which breaks the bag.
            comboJJJ = false;
            prompt.Show(comboJJJPrompt);
            while (!comboJJJ) yield return null;
            prompt.Hide();
            yield return Talk(tryJKJ);

            comboJKJ = false;
            prompt.Show(comboJKJPrompt);
            while (!comboJKJ) yield return null;
            prompt.Hide();
            var medpack = BreakBag();
            yield return Wait(afterBreakPause);

            // 6. "Eeeek!" Kruft walks into his old medpack and the health bar appears.
            LockPlayer("Idle");
            yield return Say(afterBreak, ZePose);
            dialogue.Hide();
            if (medpack != null)
            {
                float giveUp = Time.time + 8f;
                while (medpack.IsActive && Time.time < giveUp)
                {
                    player.CutsceneWalkTo(medpack.transform.position.x, walkSpeed);
                    yield return null;
                }
                player.CutsceneWalkTo(player.transform.position.x, walkSpeed); // stop where we are
            }
            // Turn back towards the mech (the walk left him facing the medpack).
            if (leela != null) player.SetFacing(leela.transform.position.x >= player.transform.position.x ? 1 : -1);
            StartCoroutine(FadeIn(healthBar, healthBarFadeTime));
            yield return MechSection();
        }

        /// <summary>From the bots walking over to the old mech to the end (the debug skip starts here).</summary>
        private IEnumerator MechSection()
        {
            skipped = true; // here already: no skip button any more
            LockPlayer("Idle");

            // 7. The bots take up their places at the old mech, like at the bag.
            botsMoving = 0;
            if (flyingBot != null && mackieMechMark != null)
                StartCoroutine(TrackMove(flyingBot.MoveTo(mackieMechMark.position.x, mackieSpeed, "Walk", -1)));
            if (leggyBot != null && chezMechMark != null)
                StartCoroutine(TrackMove(leggyBot.MoveTo(chezMechMark.position.x, chezSpeed, "Run", -1)));
            while (botsMoving > 0) yield return null;
            yield return Say(oldMech, ZePose);
            ReleasePlayer();

            // Walk up and hit it: only then does it fight back.
            if (leela != null) leela.Arm();
            if (!string.IsNullOrEmpty(mechPrompt)) prompt.Show(mechPrompt);
            while (leela != null && leela.Dormant) yield return null;
            prompt.Hide();
            hurtByMech = false;
            while (!hurtByMech) yield return null;

            // 8. Block.
            yield return MechTalk(canBlock);
            Allow(PlayerControls.Move | PlayerControls.Punch | PlayerControls.Kick | PlayerControls.Block);
            blocks = 0;
            prompt.Show(blockPrompt);
            while (blocks < blocksNeeded) yield return null;
            prompt.Hide();

            // 9. Parry: the same button, tapped as the kick lands.
            yield return MechTalk(parryCall);
            Allow(PlayerControls.Move | PlayerControls.Punch | PlayerControls.Kick | PlayerControls.Block | PlayerControls.Parry);
            parries = 0;
            prompt.Show(parryPrompt);
            while (parries < parriesNeeded) yield return null;
            prompt.Hide();

            // 10. The old mech was Leela all along: the kidnapping, then everything unlocks and Kruft jumps the chasm.
            if (kidnap != null)
            {
                kidnap.Play();
                yield return null;
                while (kidnap.Playing) yield return null;
            }
            Allow(PlayerControls.All);
            if (!string.IsNullOrEmpty(jumpPrompt)) prompt.Show(jumpPrompt);
            // A plain jump falls short: after a miss, teach the run-up (run back, then run at it and jump).
            falls = 0;
            if (chasmRespawn != null) chasmRespawn.Respawned += CountFall;
            int seenFalls = 0;
            bool runningBack = false;
            while (player.transform.position.x < ledgeX || !player.IsGrounded)
            {
                if (falls > seenFalls)
                {
                    seenFalls = falls;
                    runningBack = false;
                    prompt.Show(runBackPrompt);
                }
                else if (seenFalls > 0 && !runningBack && player.Input.Running && player.Input.MoveX < 0f)
                {
                    runningBack = true;
                    prompt.Show(runJumpPrompt);
                }
                yield return null;
            }
            if (chasmRespawn != null) chasmRespawn.Respawned -= CountFall;
            prompt.Hide();

            // 11. Kruft vows a beatdown and hops down after them: the exit trigger below loads Stage 1.
            LockPlayer("Idle");
            // Load Stage 1 in the background while he talks and walks, so the drop cuts straight to it.
            var exit = FindFirstObjectByType<Level.StageExit>(FindObjectsInactive.Include);
            if (exit != null) exit.Preload();
            yield return Say(beatdown, ZePose);
            dialogue.Hide();
            player.CutsceneWalkTo(dropEdgeX, walkSpeed);
            while (player.CutsceneWalking) yield return null;
            player.CutsceneLeap(dropLeap);
            // Control stays locked: the drop ends in the StageExit trigger (Stage 1 loads).
            while (true) yield return null;
        }

        private int falls;
        private void CountFall() => falls++;

        // ---------- Debug skip (editor + development builds) ----------

        private bool skipped;

        private void Update()
        {
            if (!Debug.isDebugBuild || skipped) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame) SkipToMech();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!Debug.isDebugBuild || skipped) return;
            if (GUI.Button(new Rect(Screen.width - 190, 10, 180, 34), "SKIP TO LEELA (F5)")) SkipToMech();
        }
#endif

        /// <summary>
        /// Jumps past the intro and the bag lessons to the old-mech part, with everything those leave behind:
        /// bag gone, health bar and beat ring up, on-beat judging on, Kruft standing by the bag, bots at their bag spots.
        /// </summary>
        public void SkipToMech()
        {
            if (skipped) return;
            skipped = true;
            var card = FindAnyObjectByType<TitleCard>();
            if (card != null) card.Hide();
            var cam = Camera.main != null ? Camera.main.GetComponent<FX.CameraFollow>() : null;
            if (cam != null) cam.SetZoom(0f, true);
            if (after != null) after.Abort();
            if (dialogue != null) dialogue.Hide();
            prompt.Hide();

            if (bag != null && !bag.Broken) bag.Remove();
            float bagX = bag != null ? bag.transform.position.x : player.transform.position.x;
            var body = player.Body;
            var p = body.position;
            // A few steps in front of the old mech, facing it.
            p.x = leela != null ? leela.transform.position.x - 3f : bagX - 1.2f;
            body.position = p;
            player.transform.position = p;
            player.SetFacing(1);
            if (flyingBot != null) PlaceBot(flyingBot, bagX + 1.4f);
            if (leggyBot != null) PlaceBot(leggyBot, bagX - 2.2f);

            if (healthBar != null) healthBar.SetActive(true);
            if (beatHud != null) beatHud.SetActive(true);
            BeatBonus.Enabled = true;
            Allow(PlayerControls.Move | PlayerControls.Punch | PlayerControls.Kick);
            PlayFrom(MechSection());
        }

        private static void PlaceBot(FriendBot bot, float x)
        {
            var p = bot.transform.position;
            bot.transform.position = new Vector3(x, p.y, p.z);
            bot.Play("Idle");
            bot.Face(-1);
        }

        private void OnAnyHit(DamageInfo info)
        {
            if (info.Target == null || info.Target.GetComponentInParent<PlayerController>() != player) return;
            if (info.Blocked) blocks++;
            else hurtByMech = true;
        }

        private void OnAnyParry(DamageInfo info, bool onBeat)
        {
            if (info.Target != null && info.Target.GetComponentInParent<PlayerController>() == player) parries++;
        }

        /// <summary>Dialogue while the mech is awake: her AI waits too, so she doesn't kick a frozen Kruft.</summary>
        private IEnumerator MechTalk(DialogueSequence sequence)
        {
            if (leela != null) leela.SetPaused(true);
            yield return Talk(sequence);
            if (leela != null) leela.SetPaused(false);
        }

        private int botsMoving;

        private IEnumerator TrackMove(IEnumerator move)
        {
            botsMoving++;
            yield return move;
            botsMoving--;
        }

        private void OnBagHit(DamageInfo info)
        {
            if (info.Attack == null || info.Blocked) return;
            string move = info.Attack.AnimatorState;
            if (move == "Kick") landedKick = true;
            else landedPunch = true;
            if (info.OnBeat) landedOnBeat = true;

            // Remember the moves of the current combo (a non-combo hit starts a new one).
            // A step past three (e.g. the opener whiffed, so no fresh start) spoils the chain until the next opener.
            if (!info.InCombo) chainLength = 0;
            if (chainLength < chain.Length) chain[chainLength++] = move;
            else chainLength = chain.Length + 1;
            if (info.Finisher && chainLength == 3 && chain[0] == "Attack1" && chain[2] == "Attack3")
            {
                if (chain[1] == "Attack2") comboJJJ = true;
                else if (chain[1] == "Kick") comboJKJ = true;
            }
        }

        /// <summary>Breaks the bag and pops out a medpack that waits to be picked up (no timeout).</summary>
        private HealthPack BreakBag()
        {
            if (bag == null) return null;
            Vector3 at = bag.transform.position + Vector3.up * 0.8f;
            float away = Mathf.Sign(at.x - player.transform.position.x);
            bag.Break(away);
            return healthPacks != null ? healthPacks.Spawn(at, away, float.PositiveInfinity, 0f) : null;
        }

        private void Allow(PlayerControls controls)
        {
            if (player != null) player.Input.Allowed = controls;
        }

        /// <summary>A short dialogue scene with the controls locked; the allowed set is kept for afterwards.</summary>
        private IEnumerator Talk(DialogueSequence sequence)
        {
            if (sequence == null) yield break;
            LockPlayer("Idle");
            yield return Say(sequence, ZePose);
            ReleasePlayer();
        }

        /// <summary>Kruft gestures on his own spoken lines, stands still otherwise.</summary>
        private void ZePose(DialogueSequence.Line line)
        {
            bool zeSpeaks = line.speaker != null && line.speaker.IsPlayer && !(line.text ?? "").TrimStart().StartsWith("(");
            player.PlayCutscenePose(zeSpeaks ? "Talk" : "Idle", 0.25f);
        }

        private IEnumerator RevealBeatHud() => FadeIn(beatHud, beatHudFadeTime);

        private static IEnumerator FadeIn(GameObject target, float time)
        {
            if (target == null) yield break;
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            target.SetActive(true);
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / time;
                yield return null;
            }
            group.alpha = 1f;
        }

        private bool AtBag()
        {
            if (bag == null) return true;
            float dx = bag.transform.position.x - player.transform.position.x;
            return dx > 0f && dx <= bagReach;
        }
    }
}
