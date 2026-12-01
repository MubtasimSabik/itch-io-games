using System.Collections;
using NeonRhythmBrawl.Combat;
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
    /// 1. A/D: walk to the bag.  2. J/K: land a punch and a kick.  3. Ze feels it's weak, Mackie points at the beat:
    /// the beat ring appears and on-beat hits start counting.  4. Land an on-beat hit.  5. Combo J-J-J.
    /// 6. Combo J-K-J: the bag breaks and drops a health pack.
    /// The health bar stays hidden for the whole lesson set; jump, run, parry and block stay locked until their
    /// own lessons (jump attacks are kept in the game but not taught).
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
        [Tooltip("Ze isn't impressed; ends on Mackie suggesting the beat.")]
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

        protected override bool LocksAtStart => false;

        // Lesson progress, fed by the bag's hits.
        private bool landedPunch, landedKick, landedOnBeat, comboJJJ, comboJKJ;
        private readonly string[] chain = new string[3];
        private int chainLength;

        protected override void Start()
        {
            // Nothing responds until a lesson unlocks it; the HUD starts hidden.
            if (player != null) player.Input.Allowed = PlayerControls.None;
            BeatBonus.Enabled = false;
            if (healthBar != null) healthBar.SetActive(false);
            if (beatHud != null) beatHud.SetActive(false);
            if (bag != null) bag.Hit += OnBagHit;

            if (after != null) after.Finished += Play;
            else base.Start();
        }

        private void OnDestroy()
        {
            if (after != null) after.Finished -= Play;
            if (bag != null) bag.Hit -= OnBagHit;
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
            BreakBag();
            yield return Wait(afterBreakPause);
            // Next: Leela as the training dummy (on-beat, block and parry), from the developer's script.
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

        private void BreakBag()
        {
            if (bag == null) return;
            Vector3 at = bag.transform.position + Vector3.up * 0.8f;
            float away = Mathf.Sign(at.x - player.transform.position.x);
            bag.Break(away);
            if (healthPacks != null) healthPacks.Spawn(at, away);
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

        /// <summary>Ze gestures on his own spoken lines, stands still otherwise.</summary>
        private void ZePose(DialogueSequence.Line line)
        {
            bool zeSpeaks = line.speaker != null && line.speaker.IsPlayer && !(line.text ?? "").TrimStart().StartsWith("(");
            player.PlayCutscenePose(zeSpeaks ? "Talk" : "Idle", 0.25f);
        }

        private IEnumerator RevealBeatHud()
        {
            if (beatHud == null) yield break;
            var group = beatHud.GetComponent<CanvasGroup>();
            if (group == null) group = beatHud.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            beatHud.SetActive(true);
            for (float t = 0f; t < beatHudFadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / beatHudFadeTime;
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
