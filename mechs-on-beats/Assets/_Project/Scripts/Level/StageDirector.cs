using System.Collections;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Runs a fighting stage: the player drops in from above (the tutorial's hop down continues here) with control
    /// locked until he lands, every control unlocked and full health; a short prompt after each cleared fight; the
    /// exit opens once the last fight (the boss) is cleared. Dying restarts the stage through a fade.
    /// With a <see cref="titleCard"/> (the stage's name, developer design 2026-12-02), the player is held above the
    /// level, out of sight, until the card starts fading away, so the reveal shows him landing; a restart after a
    /// death skips the card.
    /// </summary>
    public class StageDirector : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private TutorialPrompt prompt;
        [Tooltip("The stage's fights, in order. The last one is the boss.")]
        [SerializeField] private Encounter[] encounters = System.Array.Empty<Encounter>();
        [Tooltip("Switched on when the last fight is cleared (the StageExit trigger to the next stage).")]
        [SerializeField] private GameObject exit;
        [Tooltip("The stage's title card (optional). The arrival waits for it to start fading.")]
        [SerializeField] private TitleCard titleCard;

        public enum Arrival { DropIn, WalkIn }

        [Header("Story (optional)")]
        [Tooltip("Played right after the player arrives (e.g. Stage 2's opening line).")]
        [SerializeField] private Story.Cutscene openingScene;
        [Tooltip("Played once the last fight (the boss) is won, before STAGE CLEAR and the exit opening.")]
        [SerializeField] private Story.Cutscene bossOutro;
        [Tooltip("Seconds between the boss going down and the outro (let the death play).")]
        [SerializeField] private float outroDelay = 1.2f;

        [Header("Arrival")]
        [Tooltip("DropIn: he falls from where the Player is placed (Stage 1, after the tutorial's hop down). WalkIn: he " +
                 "walks from where the Player is placed (e.g. a door) to Walk In To X with controls locked (developer, " +
                 "2026-12-02: Stage 2 is walked into).")]
        [SerializeField] private Arrival arrival = Arrival.DropIn;
        [SerializeField] private float walkInToX = 3f;
        [SerializeField] private float walkInSpeed = 3.5f;

        [Header("Prompts (empty = none)")]
        [SerializeField] private string goPrompt = "GO! >>";
        [Tooltip("Shown after the boss (developer 2026-12-03: GO! >> instead of STAGE CLEAR; empty on the final stage).")]
        [SerializeField] private string clearPrompt = "GO! >>";
        [SerializeField] private float promptTime = 2f;

        [Header("Death")]
        [Tooltip("Seconds of the death animation before his line.")]
        [SerializeField] private float deathPause = 1.4f;
        [Tooltip("What he says when he goes down (Kruft: \"ugh.. respawn..\").")]
        [SerializeField] private Story.DialogueSequence deathLines;
        [SerializeField] private DialogueBox dialogue;
        [Tooltip("Each line moves on by itself after this many seconds (or on the advance key).")]
        [SerializeField] private float deathLineTime = 2.2f;
        [Tooltip("Seconds after the line before the fade and restart.")]
        [SerializeField] private float restartDelay = 0.4f;
        [Tooltip("Instead of his line, ask TRY AGAIN? / MAIN MENU (the Gauntlet turns this on itself, developer " +
                 "2026-12-13).")]
        [SerializeField] private bool retryPrompt;
        [SerializeField] private string menuScene = "MainMenu";

        /// <summary>Death asks TRY AGAIN? / MAIN MENU instead of playing the death line.</summary>
        public bool RetryPrompt { get => retryPrompt; set => retryPrompt = value; }

        [Header("Save")]
        [Tooltip("A story stage: starting it saves it as the main menu's CONTINUE point (off for the Gauntlet).")]
        [SerializeField] private bool storyCheckpoint = true;

        private bool restarting;
        // Set just before a death restart reloads the scene: the reloaded stage skips its title card.
        private static bool skipTitleOnce;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            skipTitleOnce = false;
            retryScene = null;
        }

        // The scene being replayed after a death; any other scene loading clears it.
        private static string retryScene;

        /// <summary>
        /// This stage was restarted after the player died (developer 2026-12-02: a retry skips the intro talks, opening
        /// line and boss pre-fight dialogue, straight to the fights). Stays true until another scene is loaded.
        /// </summary>
        public static bool IsRetry => retryScene != null && retryScene == SceneManager.GetActiveScene().name;
        private Coroutine promptRoutine;

        private void OnEnable() => GameEvents.OnPlayerDied += OnPlayerDied;
        private void OnDisable() => GameEvents.OnPlayerDied -= OnPlayerDied;

        private void Start()
        {
            if (retryScene != SceneManager.GetActiveScene().name) retryScene = null; // a new stage: a fresh run
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.RespawnsInPlace = false; // he goes down; this director restarts the stage
            if (storyCheckpoint) GameProgress.SaveStoryScene(SceneManager.GetActiveScene().name);
            Combat.BeatBonus.Enabled = true; // the tutorial switches it off until the beat lesson; stages always judge
            // No fights to win (a placeholder stage): the way on is open from the start.
            if (exit != null) exit.SetActive(encounters.Length == 0);
            for (int i = 0; i < encounters.Length; i++)
            {
                if (encounters[i] == null) continue;
                bool last = i == encounters.Length - 1;
                encounters[i].Cleared += last ? (System.Action)OnStageCleared : OnFightCleared;
            }
            if (player != null) StartCoroutine(ArriveThenOpen());
        }

        private IEnumerator ArriveThenOpen()
        {
            yield return Arrive();
            if (openingScene == null || IsRetry) yield break;
            yield return null;
            openingScene.Play();
            while (openingScene.Playing) yield return null;
        }

        private IEnumerator Arrive()
        {
            player.Input.Allowed = PlayerControls.None;
            if (player.Health != null) player.Health.Refill();

            if (titleCard != null && skipTitleOnce) titleCard.Hide();
            skipTitleOnce = false;

            if (arrival == Arrival.WalkIn)
            {
                // Stand in the doorway (cutscene pose, no control) while the card shows, then walk in.
                player.EnterCutscene("Idle");
                while (titleCard != null && titleCard.Showing && !titleCard.Revealing) yield return null;
                player.CutsceneWalkTo(walkInToX, walkInSpeed);
                while (player.CutsceneWalking) yield return null;
                player.ExitCutscene();
                player.Input.Allowed = PlayerControls.All;
                yield break;
            }

            if (titleCard != null && titleCard.Showing)
            {
                // Hang him in place (out of view above the level) until the card starts revealing the scene.
                var body = player.Body;
                var constraints = body.constraints;
                body.linearVelocity = Vector3.zero;
                body.constraints = RigidbodyConstraints.FreezeAll;
                while (titleCard.Showing && !titleCard.Revealing) yield return null;
                body.constraints = constraints;
            }

            // Give physics a step to settle the ground check before reading it.
            yield return new WaitForFixedUpdate();
            while (!player.IsGrounded) yield return null;
            player.Input.Allowed = PlayerControls.All;
        }

        private void OnFightCleared() => ShowPrompt(goPrompt);

        private void OnStageCleared() => StartCoroutine(StageCleared());

        private IEnumerator StageCleared()
        {
            if (bossOutro != null)
            {
                yield return new WaitForSeconds(outroDelay);
                bossOutro.Play();
                while (bossOutro.Playing) yield return null;
            }
            ShowPrompt(clearPrompt);
            if (exit != null) exit.SetActive(true);
        }

        private void ShowPrompt(string text)
        {
            if (prompt == null || string.IsNullOrEmpty(text)) return;
            if (promptRoutine != null) StopCoroutine(promptRoutine);
            promptRoutine = StartCoroutine(PromptFor(text));
        }

        private IEnumerator PromptFor(string text)
        {
            prompt.Show(text);
            yield return new WaitForSeconds(promptTime);
            prompt.Hide();
        }

        private void OnPlayerDied()
        {
            if (restarting) return;
            restarting = true;
            StartCoroutine(Restart());
        }

        private IEnumerator Restart()
        {
            if (player != null) player.Input.Allowed = PlayerControls.None;
            StoryLock.Acquire(); // enemies stand down while he lies there (the reload clears it)
            yield return new WaitForSecondsRealtime(deathPause);
            if (retryPrompt)
            {
                var card = gameObject.AddComponent<RetryCard>();
                yield return card.Play();
                if (!card.Retry)
                {
                    SceneTransition.Go(menuScene);
                    yield break;
                }
            }
            else if (dialogue != null && deathLines != null)
            {
                foreach (var line in deathLines.Lines)
                {
                    dialogue.Show(line);
                    yield return null;
                    for (float t = 0f; t < deathLineTime; t += Time.unscaledDeltaTime)
                    {
                        if (!GamePause.IsPaused && MenuInput.AdvancePressed())
                        {
                            if (dialogue.IsTyping) dialogue.Complete();
                            else break;
                        }
                        yield return null;
                    }
                }
                dialogue.Hide();
            }
            yield return new WaitForSecondsRealtime(restartDelay);
            skipTitleOnce = true;
            retryScene = SceneManager.GetActiveScene().name;
            SceneTransition.Go(SceneManager.GetActiveScene().name);
        }
    }
}
