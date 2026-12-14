using System.Collections;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// A short talk with no staging: controls lock, the lines play (Kruft gestures on his spoken lines, stays still on
    /// his thoughts "(...)"), controls come back. Started by a script, e.g. the StageDirector right after the player
    /// arrives (Stage 2's opening) or after the boss falls (George's "Back to doing dishes..").
    /// </summary>
    public class LinesCutscene : Cutscene
    {
        [SerializeField] private DialogueSequence lines;
        [Tooltip("Beat before the first line.")]
        [SerializeField] private float pauseBefore = 0.3f;

        // Never plays on load; whoever owns the moment calls Play().
        protected override void Start() { }

        protected override IEnumerator Run()
        {
            yield return Wait(pauseBefore);
            yield return Say(lines, ZeTalks);
        }

        /// <summary>Talking gestures on Kruft's spoken lines; still on others' lines and on his thoughts "(...)".</summary>
        protected void ZeTalks(DialogueSequence.Line line)
        {
            bool zeSpeaks = line.speaker != null && line.speaker.IsPlayer && !(line.text ?? "").TrimStart().StartsWith("(");
            player.PlayCutscenePose(zeSpeaks ? "Talk" : "Idle", 0.25f);
        }
    }
}
