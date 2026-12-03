using System.Collections;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.UI;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Base for scripted scenes. Subclasses write the scene as a coroutine (<see cref="Run"/>) using the helpers here:
    /// say a dialogue sequence, wait, move characters, play poses. The player's controls are locked for the whole
    /// scene (developer rule: dialogue = cutscene = no control) and handed back at the end.
    /// </summary>
    public abstract class Cutscene : MonoBehaviour
    {
        [SerializeField] protected PlayerController player;
        [SerializeField] protected DialogueBox dialogue;
        [Tooltip("Start automatically when the scene loads.")]
        [SerializeField] private bool playOnStart = true;

        public bool Playing { get; private set; }
        public event System.Action Finished;

        protected virtual void Start()
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (Playing) return;
            StartCoroutine(PlayRoutine());
        }

        /// <summary>Stops the scene where it is (debug skips): no Finished event; the caller sorts out the player.</summary>
        public void Abort()
        {
            StopAllCoroutines();
            Playing = false;
            SetLocked(false);
            if (dialogue != null) dialogue.Hide();
        }

        /// <summary>Restarts this scene from <paramref name="section"/> instead of the top (debug skips).</summary>
        protected void PlayFrom(IEnumerator section)
        {
            StopAllCoroutines();
            Playing = false;
            StartCoroutine(PlayRoutine(section));
        }

        private IEnumerator PlayRoutine() => PlayRoutine(Run());

        private IEnumerator PlayRoutine(IEnumerator body)
        {
            Playing = true;
            FindMissingRefs();
            if (LocksAtStart) LockPlayer(StartPose);
            yield return body;
            if (dialogue != null) dialogue.Hide();
            if (locked) ReleasePlayer();
            Playing = false;
            Finished?.Invoke();
        }

        /// <summary>
        /// A scene whose player or dialogue box link is missing finds them itself (2026-12-03: Stan's defeat line was
        /// wired from another open scene, Unity dropped the cross-scene links on save, and the line silently never
        /// played in the build).
        /// </summary>
        private void FindMissingRefs()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (dialogue == null) dialogue = FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);
            if (player == null || dialogue == null)
                Debug.LogWarning($"[Cutscene] '{name}' is missing its {(player == null ? "player" : "dialogue box")}.", this);
        }

        private bool locked;

        /// <summary>Tracks this scene's hold on the player in the shared StoryLock (enemies freeze while it's held).</summary>
        private void SetLocked(bool value)
        {
            if (value == locked) return;
            locked = value;
            if (value) StoryLock.Acquire();
            else StoryLock.Release();
        }

        protected virtual void OnDisable() => SetLocked(false);

        /// <summary>The player's pose when the scene begins.</summary>
        protected virtual string StartPose => "Idle";

        /// <summary>
        /// False for scripts that mostly let the player play (e.g. a tutorial) and lock only around their dialogue
        /// with <see cref="LockPlayer"/> / <see cref="ReleasePlayer"/>.
        /// </summary>
        protected virtual bool LocksAtStart => true;

        /// <summary>Takes the controls away and holds the player in <paramref name="pose"/>.</summary>
        protected void LockPlayer(string pose = "Idle")
        {
            SetLocked(true);
            if (player != null) player.EnterCutscene(pose);
        }

        /// <summary>Hands the controls back.</summary>
        protected void ReleasePlayer()
        {
            SetLocked(false);
            if (dialogue != null) dialogue.Hide();
            if (player != null) player.ExitCutscene();
        }

        protected abstract IEnumerator Run();

        // ---------- Helpers ----------

        /// <summary>
        /// Plays every line, waiting for the advance input between them (pressing while text types finishes the line).
        /// <paramref name="onLine"/> runs as each line starts, e.g. to switch the player to a talking pose.
        /// </summary>
        protected IEnumerator Say(DialogueSequence sequence, System.Action<DialogueSequence.Line> onLine = null)
        {
            if (sequence == null || dialogue == null) yield break;
            foreach (var line in sequence.Lines)
            {
                onLine?.Invoke(line);
                dialogue.Show(line);
                yield return null; // don't let the press that closed the last line skip this one
                while (true)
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

        protected static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }
    }
}
