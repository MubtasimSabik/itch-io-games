using System.Collections;
using NeonRhythmBrawl.Level;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// A boss's pre-fight talk (developer design 2026-12-02, Stage 1's George): the boss waits dormant (idle, no AI,
    /// can't be hurt) until he is <see cref="screenFraction"/> of the way into the screen from the right edge and the
    /// player is on the ground; then the controls lock, the boss turns to the player, the lines play, and the boss
    /// wakes and its <see cref="fight"/> begins (gates close, camera locks). The fight's own trigger is switched off
    /// (<c>Encounter.beginOnEnter</c>), so only this starts it. <see cref="companions"/> (grunts brought along) wait
    /// and wake the same way.
    /// </summary>
    public class BossIntroCutscene : Cutscene
    {
        [SerializeField] private DormantEnemy boss;
        [Tooltip("Grunts that come with the boss: they wait dormant like him and wake with him when the talk ends.")]
        [SerializeField] private DormantEnemy[] companions = new DormantEnemy[0];
        [SerializeField] private Encounter fight;
        [SerializeField] private DialogueSequence lines;
        [Tooltip("How far into the screen (from the right edge) the boss must be before the talk starts. 0.3 = 30%.")]
        [SerializeField, Range(0f, 1f)] private float screenFraction = 0.3f;
        [Tooltip("Switched to when the talk ends, as the fight starts (Stage 4: the level opens on the tutorial's tense " +
                 "villain music and the real Stage 4 track starts with Leela's fight). Empty = the music carries on.")]
        [SerializeField] private Core.BeatMap fightSong;
        [Tooltip("Flame vents in the arena that stay shut through the talk and open as the fight starts (Stage 3's boss " +
                 "vents, developer 2026-12-03). Mark them Starts Closed.")]
        [SerializeField] private FlameVent[] ventsToOpen = new FlameVent[0];
        [Tooltip("Also shut every flame vent inside this fight's arena (its camera lock range) until the fight starts, " +
                 "without listing them above.")]
        [SerializeField] private bool closeArenaVents = true;
        [Tooltip("Beat between the controls locking and the first line.")]
        [SerializeField] private float pauseBefore = 0.4f;

        private bool started;

        public DormantEnemy Boss => boss;
        public Encounter Fight => fight;
        public Core.BeatMap FightSong => fightSong;

        private readonly System.Collections.Generic.List<FlameVent> closedVents = new System.Collections.Generic.List<FlameVent>();

        // Never plays on load: Update starts it when the boss comes into view. Shuts the arena's vents meanwhile
        // (developer 2026-12-03: Stage 3's boss vents stay quiet through Stan's talk and open with the fight).
        protected override void Start()
        {
            foreach (var vent in ventsToOpen)
                if (vent != null && !closedVents.Contains(vent)) closedVents.Add(vent);
            if (closeArenaVents && fight != null)
            {
                fight.GetLockRange(out float min, out float max);
                foreach (var vent in FindObjectsByType<FlameVent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (vent.CenterX >= min && vent.CenterX <= max && !closedVents.Contains(vent)) closedVents.Add(vent);
            }
            foreach (var vent in closedVents) vent.Close();
        }

        private void Update()
        {
            if (started || boss == null || player == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(boss.transform.position);
            bool inView = v.z > 0f && v.x <= 1f - screenFraction && v.y > 0f && v.y < 1f;
            // Lock only on the ground: a cutscene that grabs him mid-jump would leave him hanging.
            if (!inView || !player.IsGrounded) return;
            started = true;
            Play();
        }

        protected override IEnumerator Run()
        {
            int towardPlayer = player.transform.position.x < boss.transform.position.x ? -1 : 1;
            boss.Face(towardPlayer);
            // A retry after dying skips the talk (developer 2026-12-02): straight into the fight.
            if (!StageDirector.IsRetry)
            {
                yield return Wait(pauseBefore);
                yield return Say(lines);
            }
            if (fightSong != null && Core.BeatClock.Instance != null) Core.BeatClock.Instance.PlaySong(fightSong);

            // Wake first: waking runs the controller's Start (an unaware patrol) and re-marks it aware a frame later;
            // begin the fight after that so the gates close on a boss that's already coming.
            boss.Wake();
            foreach (var companion in companions)
                if (companion != null) companion.Wake();
            yield return null;
            yield return null;
            if (fight != null) fight.Begin();
            foreach (var vent in closedVents) vent.Open();
        }
    }
}
