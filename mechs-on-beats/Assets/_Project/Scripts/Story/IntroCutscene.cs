using System.Collections;
using NeonRhythmBrawl.Friends;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// The game's opening (developer design 2026-12-02): the player sits in his chair at home with the leggy bot
    /// beside him (no lines yet). The flying bot flies in from the right and talks to him. When the conversation ends
    /// the player stands up and the tutorial begins. The player talks with gestures on his own lines and sits idle
    /// on everyone else's.
    /// </summary>
    public class IntroCutscene : Cutscene
    {
        [SerializeField] private FriendBot flyingBot;
        [SerializeField] private FriendBot leggyBot;
        [SerializeField] private DialogueSequence conversation;
        [Tooltip("Where the flying bot starts, relative to the player (off-screen).")]
        [SerializeField] private float flyInFrom = 13f;
        [Tooltip("Where it stops, relative to the player.")]
        [SerializeField] private float flyInTo = 2.2f;
        [SerializeField] private float flySpeed = 4f;
        [SerializeField] private float startDelay = 1.2f;
        [Tooltip("Length of the player's stand-up animation.")]
        [SerializeField] private float standUpTime = 1f;

        protected override string StartPose => "Sit";

        protected override IEnumerator Run()
        {
            float px = player.transform.position.x;
            if (leggyBot != null) leggyBot.Face(player.transform.position.x > leggyBot.transform.position.x ? 1 : -1);

            if (flyingBot != null)
            {
                var p = flyingBot.transform.position;
                flyingBot.transform.position = new Vector3(px + flyInFrom, p.y, p.z);
            }
            yield return Wait(startDelay);
            if (flyingBot != null)
            {
                yield return flyingBot.MoveTo(px + flyInTo, flySpeed, "Walk");
                flyingBot.Face(-1); // looking at the player
            }

            yield return Say(conversation, line =>
                player.PlayCutscenePose(line.speaker != null && line.speaker.IsPlayer ? "SitTalk" : "Sit", 0.25f));

            player.PlayCutscenePose("StandUp", 0.15f);
            yield return Wait(standUpTime);
        }
    }
}
