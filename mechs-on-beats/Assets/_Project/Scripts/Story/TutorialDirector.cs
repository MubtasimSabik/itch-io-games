using System.Collections;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.UI;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Runs the tutorial's lessons after the intro (developer script 2026-12-02): a prompt at the top of the screen
    /// says what to do, the script waits until the player has done it, and short dialogue scenes (controls locked)
    /// sit between the lessons. More lessons get added here as the developer writes them.
    /// </summary>
    public class TutorialDirector : Cutscene
    {
        [Tooltip("Starts when this finishes (the intro). Empty = starts with the scene.")]
        [SerializeField] private Cutscene after;
        [SerializeField] private TutorialPrompt prompt;
        [SerializeField] private PunchingBag bag;

        [Header("1. Move to the bag")]
        [TextArea] [SerializeField] private string movePrompt = "<color=#00F0FF>A</color>  <color=#00F0FF>D</color>  to move around";
        [Tooltip("The player is 'at the bag' when this close to it, on its left.")]
        [SerializeField] private float bagReach = 2.4f;
        [SerializeField] private DialogueSequence atTheBag;

        [Header("2. Punch and kick")]
        [TextArea] [SerializeField] private string attackPrompt = "Press <color=#00F0FF>J</color> to punch, <color=#00F0FF>K</color> to kick";

        protected override bool LocksAtStart => false;

        protected override void Start()
        {
            if (after != null) after.Finished += Play;
            else base.Start();
        }

        private void OnDestroy()
        {
            if (after != null) after.Finished -= Play;
        }

        protected override IEnumerator Run()
        {
            // 1. Walk over to the bag.
            prompt.Show(movePrompt);
            while (!AtBag()) yield return null;
            prompt.Hide();

            LockPlayer("Idle");
            yield return Say(atTheBag);
            ReleasePlayer();

            // 2. Punch and kick (next lessons come from the developer).
            prompt.Show(attackPrompt);
            while (true) yield return null;
        }

        private bool AtBag()
        {
            if (bag == null) return true;
            float dx = bag.transform.position.x - player.transform.position.x;
            return dx > 0f && dx <= bagReach;
        }
    }
}
