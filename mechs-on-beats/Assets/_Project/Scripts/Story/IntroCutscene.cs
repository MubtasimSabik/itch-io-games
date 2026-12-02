using System.Collections;
using NeonRhythmBrawl.Friends;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// The game's opening (developer script 2026-12-02). Kruft sits in his chair, bored, with Chez beside him. Mackie flies
    /// in and talks him into training. Mackie flies off behind the punching bag (to its right), Chez runs to the
    /// bag's left, Kruft wonders why he has a robot butler and gets up. Then the tutorial takes over.
    /// Kruft gestures on his spoken lines and sits still on everyone else's and on thoughts (lines in brackets).
    /// </summary>
    public class IntroCutscene : Cutscene
    {
        [SerializeField] private FriendBot flyingBot;
        [SerializeField] private FriendBot leggyBot;

        [Header("Lines")]
        [Tooltip("Kruft, alone and bored, before Mackie arrives.")]
        [SerializeField] private DialogueSequence wakeUp;
        [Tooltip("After Mackie arrives, until he leads the way to the bag.")]
        [SerializeField] private DialogueSequence conversation;
        [Tooltip("Chez, as Mackie heads for the bag.")]
        [SerializeField] private DialogueSequence chezCheer;
        [Tooltip("Kruft, once both bots are off to the bag.")]
        [SerializeField] private DialogueSequence zeThought;

        [Header("Mackie flies in")]
        [Tooltip("Where Mackie starts, in metres right of Kruft (off-screen).")]
        [SerializeField] private float flyInFrom = 13f;
        [Tooltip("Where he stops, in metres right of Kruft.")]
        [SerializeField] private float flyInTo = 2.2f;
        [SerializeField] private float flySpeed = 4f;
        [Tooltip("Seconds after the title card has faded before the first line.")]
        [SerializeField] private float startDelay = 1.0f;
        [Tooltip("Metres the camera moves in on Kruft for the opening (eases back out when he stands up).")]
        [SerializeField] private float introZoom = 5f;
        [Tooltip("Opening framing shift: x moves the view (cancels the facing lead so Kruft is centred), y lowers the " +
                 "camera so Kruft sits above the dialogue box.")]
        [SerializeField] private Vector2 introShift = new Vector2(-1f, -1f);
        [Tooltip("The chapter title shown first; the intro waits for it.")]
        [SerializeField] private UI.TitleCard titleCard;

        [Header("Off to the punching bag")]
        [Tooltip("Mackie's spot behind the bag (only X is used).")]
        [SerializeField] private Transform mackieBagMark;
        [Tooltip("Chez's spot in front of the bag (only X is used).")]
        [SerializeField] private Transform chezBagMark;
        [Tooltip("Seconds after Mackie sets off before Chez speaks.")]
        [SerializeField] private float chezCheerDelay = 0.6f;
        [SerializeField] private float chezRunSpeed = 6f;
        [Tooltip("Seconds after Chez sets off before Kruft's thought.")]
        [SerializeField] private float thoughtDelay = 0.8f;
        [Tooltip("Length of Kruft's stand-up animation.")]
        [SerializeField] private float standUpTime = 1f;

        protected override string StartPose => "Sit";

        protected override IEnumerator Run()
        {
            float px = player.transform.position.x;
            if (leggyBot != null) leggyBot.Face(px > leggyBot.transform.position.x ? 1 : -1);
            if (flyingBot != null)
            {
                var p = flyingBot.transform.position;
                flyingBot.transform.position = new Vector3(px + flyInFrom, p.y, p.z);
            }

            var cam = Camera.main != null ? Camera.main.GetComponent<FX.CameraFollow>() : null;
            if (cam != null) cam.SetShot(introZoom, introShift, true); // already framed when the title card fades
            while (titleCard != null && titleCard.Showing) yield return null;
            yield return Wait(startDelay);
            yield return Say(wakeUp, ZePose);

            if (flyingBot != null) yield return flyingBot.MoveTo(px + flyInTo, flySpeed, "Walk", -1);
            yield return Say(conversation, ZePose);

            // Mackie leads the way; Chez cheers and runs after him.
            if (flyingBot != null && mackieBagMark != null)
                StartCoroutine(flyingBot.MoveTo(mackieBagMark.position.x, flySpeed, "Walk", -1));
            yield return Wait(chezCheerDelay);
            yield return Say(chezCheer, ZePose);
            if (leggyBot != null && chezBagMark != null)
                StartCoroutine(leggyBot.MoveTo(chezBagMark.position.x, chezRunSpeed, "Run", -1));
            yield return Wait(thoughtDelay);
            yield return Say(zeThought, ZePose);

            player.PlayCutscenePose("StandUp", 0.15f);
            if (cam != null) cam.SetZoom(0f); // ease back out as he gets up
            yield return Wait(standUpTime);
        }

        /// <summary>Talking gestures on Kruft's spoken lines; still on others' lines and on his thoughts "(...)".</summary>
        private void ZePose(DialogueSequence.Line line)
        {
            bool zeSpeaks = line.speaker != null && line.speaker.IsPlayer && !(line.text ?? "").TrimStart().StartsWith("(");
            player.PlayCutscenePose(zeSpeaks ? "SitTalk" : "Sit", 0.25f);
        }
    }
}
