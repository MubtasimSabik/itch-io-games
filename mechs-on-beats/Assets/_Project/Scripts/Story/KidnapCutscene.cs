using System.Collections;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.Level;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// The tutorial's turn (developer script 2026-12-02), played by TutorialDirector after the parry lesson:
    /// the old mech (Leela) lies broken, the bots gather behind her, Mackie jokes about the price, Leela calls
    /// "Boys! Now!" (the chill music stops, the villains' song starts), George, Stan and Mike crash through the roof
    /// behind the bots, Stan and Mike grab Chez and Mackie, Leela gets up, they gloat, the right wall blows up, the
    /// villains run for the hole, the floor in front of Kruft breaks away as he slides back, and the bots call out
    /// to jump. Controls are locked throughout. All timings and positions are fields; the villains are
    /// DormantEnemy instances (AI off) moved by script.
    /// </summary>
    public class KidnapCutscene : Cutscene
    {
        [Header("Cast")]
        [SerializeField] private DormantEnemy leela;
        [SerializeField] private FriendBot flyingBot;
        [SerializeField] private FriendBot leggyBot;
        [SerializeField] private DormantEnemy george;
        [SerializeField] private DormantEnemy stan;
        [SerializeField] private DormantEnemy mike;

        [Header("Marks (X used, villains' Z too)")]
        [SerializeField] private Transform mackieBehindMark;
        [SerializeField] private Transform chezBehindMark;
        [SerializeField] private Transform georgeLanding;
        [SerializeField] private Transform stanLanding;
        [SerializeField] private Transform mikeLanding;

        [Header("World")]
        [SerializeField] private TutorialRoom room;
        [SerializeField] private BeatClock beatClock;
        [Tooltip("The villains' song (its beat map; the clip comes from it). Empty = the music just stops.")]
        [SerializeField] private BeatMap villainSong;

        [Header("Lines")]
        [Tooltip("Mackie: good thing we only paid a dollar for it.")]
        [SerializeField] private DialogueSequence cheapMech;
        [Tooltip("Leela: Boys! Now! (the music changes as she says it).")]
        [SerializeField] private DialogueSequence boysNow;
        [Tooltip("George, Mike, Stan gloating.")]
        [SerializeField] private DialogueSequence gloat;
        [Tooltip("Leela: So long sucker!")]
        [SerializeField] private DialogueSequence soLong;
        [Tooltip("Mackie and Chez, carried off: press Space to jump.")]
        [SerializeField] private DialogueSequence jumpCall;

        [Header("Leela breaks")]
        [SerializeField] private float brokenPause = 1.2f;
        [SerializeField] private float mackieSpeed = 4f;
        [SerializeField] private float chezSpeed = 6f;

        [Header("Villains drop in")]
        [SerializeField] private float dropHeight = 9f;
        [SerializeField] private float dropGravity = 32f;
        [Tooltip("Seconds between each villain's drop.")]
        [SerializeField] private float dropStagger = 0.35f;
        [SerializeField, Range(0f, 1f)] private float landShake = 0.55f;
        [SerializeField] private AudioClip[] landSounds;

        [Header("Grab")]
        [Tooltip("How far right of a bot its grabber stops to reach it.")]
        [SerializeField] private float grabReach = 0.9f;
        [SerializeField] private float villainWalkSpeed = 2.5f;
        [Tooltip("Seconds into the punch clip when the hand closes on the bot.")]
        [SerializeField] private float grabMoment = 0.35f;
        [Tooltip("Where a carried bot sits relative to the hand.")]
        [SerializeField] private Vector3 carryOffset = new Vector3(0f, -0.35f, 0f);

        [Header("Getaway")]
        [SerializeField] private float leelaStandUpTime = 1f;
        [SerializeField] private float villainRunSpeed = 7f;
        [Tooltip("Villains vanish once past this X (beyond the blown-out wall).")]
        [SerializeField] private float exitX = 14f;
        [Tooltip("Kruft takes a few steps after them to here before the floor gives way.")]
        [SerializeField] private float zeChaseX = 3.4f;
        [Tooltip("He slides back to this far behind the broken floor's edge.")]
        [SerializeField] private float slideMargin = 1.0f;
        [SerializeField] private float slideSpeed = 6f;

        [Header("Camera")]
        [Tooltip("The camera frames this X during the scene (between Kruft and the wall), then goes back to Kruft.")]
        [SerializeField] private float cameraFocusX = 5f;
        [Tooltip("When the floor breaks the camera shifts here, to keep Kruft (sliding back) and the chasm in frame.")]
        [SerializeField] private float cameraSlideFocusX = 3.5f;

        private Transform focus;

        private bool carrying;
        private int busy;

        protected override string StartPose => "Idle";

        protected override IEnumerator Run()
        {
            var cam = Camera.main != null ? Camera.main.GetComponent<FX.CameraFollow>() : null;
            focus = new GameObject("CutsceneCameraFocus").transform;
            focus.position = new Vector3(cameraFocusX, player.transform.position.y, 0f);
            if (cam != null) cam.Retarget(focus);
            yield return Scene();
            if (cam != null) cam.Retarget(player.transform);
            Destroy(focus.gameObject);
        }

        private IEnumerator Scene()
        {
            // 1. The old mech goes down for good... apparently.
            leela.BecomeActor();
            leela.Play("Dead", 0.15f);
            yield return Wait(brokenPause);

            // 2. The bots gather behind her and joke about it.
            busy = 0;
            if (flyingBot != null && mackieBehindMark != null)
                StartCoroutine(Track(flyingBot.MoveTo(mackieBehindMark.position.x, mackieSpeed, "Walk", -1)));
            if (leggyBot != null && chezBehindMark != null)
                StartCoroutine(Track(leggyBot.MoveTo(chezBehindMark.position.x, chezSpeed, "Run", -1)));
            while (busy > 0) yield return null;
            yield return Say(cheapMech);

            // 3. "Boys! Now!": the chill music cuts and the villains' theme kicks in.
            bool switched = false;
            yield return Say(boysNow, _ => { SwitchMusic(); switched = true; });
            if (!switched) SwitchMusic();
            dialogue.Hide();

            // 4. George, Stan and Mike crash through the roof behind the bots.
            busy = 0;
            StartCoroutine(Track(Drop(george, georgeLanding, "AttackStomp")));
            yield return Wait(dropStagger);
            StartCoroutine(Track(Drop(stan, stanLanding, "Idle")));
            yield return Wait(dropStagger);
            StartCoroutine(Track(Drop(mike, mikeLanding, "Idle")));
            while (busy > 0) yield return null;
            yield return Wait(0.3f);

            // 5. Stan grabs Chez, Mike grabs Mackie.
            carrying = true;
            busy = 0;
            StartCoroutine(Track(Grab(stan, stanLanding, leggyBot, "Run")));
            StartCoroutine(Track(Grab(mike, mikeLanding, flyingBot, "Attack")));
            while (busy > 0) yield return null;

            // 6. Leela gets up; they gloat.
            leela.Play("Idle", 0.8f);
            yield return Wait(leelaStandUpTime);
            yield return Say(gloat);
            yield return Say(soLong);
            dialogue.Hide();

            // 7. The wall blows; they run for it; the floor gives way under Kruft's feet as he goes after them.
            if (room != null) room.BlowWall();
            yield return Wait(0.5f);
            busy = 0;
            foreach (var villain in new[] { leela, george, stan, mike })
                if (villain != null) StartCoroutine(Track(RunOff(villain)));
            player.CutsceneWalkTo(zeChaseX, 3.5f);
            float safeX = room != null ? room.ChasmFarX + 0.5f : 0f;
            while (leela != null && leela.transform.position.x < safeX) yield return null;
            if (room != null) room.BreakChasm();
            if (focus != null) focus.position = new Vector3(cameraSlideFocusX, focus.position.y, 0f);
            float slideTo = room != null ? room.ChasmNearX - slideMargin : player.transform.position.x - 3f;
            player.CutsceneSlideTo(slideTo, slideSpeed);
            while (busy > 0) yield return null;
            carrying = false;
            if (room != null) room.OpenExit();
            while (player.CutsceneWalking) yield return null;
            yield return Wait(0.4f);
            player.PlayCutscenePose("Idle", 0.25f);
            player.SetFacing(1);

            // 8. From somewhere beyond the hole...
            yield return Say(jumpCall);
        }

        private void SwitchMusic()
        {
            if (beatClock != null) beatClock.PlaySong(villainSong);
        }

        private IEnumerator Track(IEnumerator routine)
        {
            busy++;
            yield return routine;
            busy--;
        }

        private IEnumerator Drop(DormantEnemy villain, Transform landing, string fallState)
        {
            if (villain == null || landing == null) yield break;
            villain.gameObject.SetActive(true);
            villain.BecomeActor();
            villain.Face(-1);
            var t = villain.transform;
            Vector3 ground = landing.position;
            t.position = ground + Vector3.up * dropHeight;
            villain.Play(fallState, 0.05f);
            if (room != null) room.RoofBurst(ground.x, ground.z);

            float v = 0f;
            while (t.position.y > ground.y)
            {
                v += dropGravity * Time.deltaTime;
                var p = t.position;
                p.y = Mathf.Max(ground.y, p.y - v * Time.deltaTime);
                t.position = p;
                yield return null;
            }
            villain.Play("Stagger", 0.05f); // heavy landing
            if (FX.ScreenShake.Instance != null) FX.ScreenShake.Instance.AddTrauma(landShake);
            PlaySounds(landSounds);
            yield return Wait(0.5f);
            villain.Play("Idle", 0.25f);
        }

        /// <summary>Walk up to the bot, swing the punch as a grab, then carry it back to the landing spot.</summary>
        private IEnumerator Grab(DormantEnemy villain, Transform home, FriendBot bot, string struggleState)
        {
            if (villain == null || bot == null) yield break;
            float reachX = bot.transform.position.x + grabReach;
            yield return Slide(villain, reachX, villainWalkSpeed, "Approach");
            villain.Face(-1);
            villain.Play("AttackPunch", 0.1f);
            yield return Wait(grabMoment);

            var hand = villain.Animator != null && villain.Animator.isHuman
                ? villain.Animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null) hand = villain.transform;
            bot.Play(struggleState);
            StartCoroutine(Carry(bot, hand));
            yield return Wait(0.4f);

            if (home != null) yield return Slide(villain, home.position.x, villainWalkSpeed, "Approach");
            villain.Face(-1);
            villain.Play("Idle", 0.2f);
        }

        /// <summary>Keeps the bot in the villain's hand (follows the bone, keeps its own upright rotation).</summary>
        private IEnumerator Carry(FriendBot bot, Transform hand)
        {
            while (carrying && bot != null && bot.gameObject.activeInHierarchy && hand != null)
            {
                bot.transform.position = hand.position + carryOffset;
                yield return null;
            }
        }

        private IEnumerator RunOff(DormantEnemy villain)
        {
            yield return Slide(villain, exitX, villainRunSpeed, "Chase");
            villain.gameObject.SetActive(false);
            if (villain == stan && leggyBot != null) leggyBot.gameObject.SetActive(false);
            if (villain == mike && flyingBot != null) flyingBot.gameObject.SetActive(false);
        }

        /// <summary>Moves a villain along X playing <paramref name="state"/>, facing the way it goes.</summary>
        private static IEnumerator Slide(DormantEnemy villain, float x, float speed, string state)
        {
            var t = villain.transform;
            float dx = x - t.position.x;
            if (Mathf.Abs(dx) < 0.02f) yield break;
            villain.Face(dx > 0f ? 1 : -1);
            villain.Play(state, 0.15f);
            while (Mathf.Abs(x - t.position.x) > 0.02f)
            {
                var p = t.position;
                p.x = Mathf.MoveTowards(p.x, x, speed * Time.deltaTime);
                t.position = p;
                yield return null;
            }
        }

        private void PlaySounds(AudioClip[] clips)
        {
            if (clips == null) return;
            var at = Camera.main != null ? Camera.main.transform.position : transform.position;
            foreach (var clip in clips)
                if (clip != null) AudioSource.PlayClipAtPoint(clip, at, 0.9f * GameSettings.FxVolume);
        }
    }
}
