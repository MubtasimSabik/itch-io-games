using System.Collections;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Level;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// The end of the story (developer script 2026-12-02), played by Stage 4's StageDirector once Leela is beaten for
    /// good: her last words, Kruft and Chez walk up in front of the cage, it bursts on the lift and Mackie drops down
    /// between them, the three of them
    /// talk, and they walk off back towards the workshop while the camera rises and the screen fades to black into the
    /// end card ("Thank you for playing this demo", any key). The music turns chill (<see cref="endSong"/>) and the
    /// HUD (health, stamina, beat ring) fades away as soon as she's beaten. The story counts as finished (Gauntlet
    /// unlocks) and the game returns to <see cref="nextScene"/>.
    /// </summary>
    public class FinaleEndingCutscene : LinesCutscene
    {
        [Tooltip("Played first, before the cage bursts (Leela: \"Nooooooo!\" / \"We were so close to being lazy!\").")]
        [SerializeField] private DialogueSequence bossLines;
        [SerializeField] private FriendBot mackie;
        [Tooltip("Everything under these flies apart (bars, base, lid...). Mackie must not be under them.")]
        [SerializeField] private Transform[] cageParts = new Transform[0];
        [SerializeField] private Light cageLight;
        [SerializeField] private AudioClip breakSound;
        [SerializeField] private float breakDelay = 0.6f;

        [Header("Winding down")]
        [Tooltip("Played the moment the ending starts (background_2: the chill one). Empty = the stage music keeps going.")]
        [SerializeField] private BeatMap endSong;
        [SerializeField] private float hudFadeTime = 1f;
        [Tooltip("The last screen (built at runtime if empty).")]
        [SerializeField] private UI.EndCard endCard;

        [Header("In front of the cage")]
        [Tooltip("Chez (his follower is paused while he's walked into place, and back on for the walk home). " +
                 "Found in the scene if empty.")]
        [SerializeField] private FriendFollower chez;
        [Tooltip("Where Kruft and Chez stand, x from the cage's centre (Kruft left of it, Chez right).")]
        [SerializeField] private float zeAtCage = -1.1f;
        [SerializeField] private float chezAtCage = 1.1f;
        [SerializeField] private float zeWalkSpeed = 3f;
        [SerializeField] private float chezWalkSpeed = 3.2f;

        [Header("Mackie flies down")]
        [SerializeField] private float mackieSpeed = 5f;
        [Tooltip("How far beside Kruft Mackie stops.")]
        [SerializeField] private float mackieGap = 1.5f;
        [Tooltip("Mackie hovers this high over the floor Kruft stands on.")]
        [SerializeField] private float mackieHover = 0.4f;
        [SerializeField] private float botZ = 0.6f;

        [Header("Walking off")]
        [Tooltip("Direction they walk home: -1 = left (back the way they came).")]
        [SerializeField] private int walkDirection = -1;
        [SerializeField] private float walkDistance = 14f;
        [SerializeField] private float walkSpeed = 2.6f;
        [Tooltip("How far the camera rises (eased) as they walk off.")]
        [SerializeField] private float cameraRise = 9f;
        [Tooltip("Seconds of walking before the fade to black starts.")]
        [SerializeField] private float fadeAfter = 2.2f;
        [SerializeField] private string nextScene = "MainMenu";

        protected override IEnumerator Run()
        {
            if (endSong != null && BeatClock.Instance != null) BeatClock.Instance.PlaySong(endSong);
            StartCoroutine(HideHud());
            if (bossLines != null) yield return Say(bossLines, ZeTalks);

            // Kruft and Chez walk up in front of the cage first (developer 2026-12-03), then it breaks.
            Vector3 centre = mackie != null ? mackie.transform.position : transform.position;
            yield return GatherAtCage(centre.x);
            yield return Wait(breakDelay);

            if (mackie != null) mackie.transform.SetParent(null, true);
            CageRescueCutscene.Break(cageParts, centre, cageLight, new Vector2(3f, 7f), 0.5f, breakSound);
            yield return Wait(0.6f);

            if (mackie != null)
            {
                // Straight down from the cage, between Kruft and Chez.
                var target = new Vector3(centre.x, player.transform.position.y + mackieHover, botZ);
                yield return Fly(target, -1);
            }
            yield return Wait(0.3f);

            yield return base.Run();

            // Home time: Chez follows again.
            if (chez != null) chez.enabled = true;
            GameProgress.MarkStoryCompleted();
            player.CutsceneWalkTo(player.transform.position.x + walkDirection * walkDistance, walkSpeed);
            if (mackie != null) StartCoroutine(MackieTrails());
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.SetShot(0f, new Vector2(0f, cameraRise));
            yield return Wait(fadeAfter);
            if (endCard == null) endCard = gameObject.AddComponent<UI.EndCard>();
            yield return endCard.Play();
            SceneTransition.Go(nextScene);
            // The load ends this scene; hold here so the director never gets to STAGE CLEAR.
            while (true) yield return null;
        }

        /// <summary>Health (with stamina under it) and the beat ring fade out: the fighting's over.</summary>
        private IEnumerator HideHud()
        {
            var hud = FindAnyObjectByType<UI.PlayerHealthHUD>();
            if (hud == null) yield break;
            var parts = new[] { hud.transform.Find("PlayerHealth"), hud.transform.Find("BeatRing") };
            var groups = new System.Collections.Generic.List<CanvasGroup>();
            foreach (var part in parts)
            {
                if (part == null) continue;
                var group = part.GetComponent<CanvasGroup>();
                if (group == null) group = part.gameObject.AddComponent<CanvasGroup>();
                groups.Add(group);
            }
            for (float t = 0f; t < hudFadeTime; t += Time.unscaledDeltaTime)
            {
                foreach (var g in groups) g.alpha = Mathf.Min(g.alpha, 1f - t / hudFadeTime);
                yield return null;
            }
            foreach (var g in groups) g.alpha = 0f;
        }

        /// <summary>Kruft walks to the cage's left, Chez (follower paused) to its right; they end facing each other.</summary>
        private IEnumerator GatherAtCage(float cageX)
        {
            if (chez == null) chez = FindAnyObjectByType<FriendFollower>();
            float y = player.transform.position.y;
            player.CutsceneWalkTo(cageX + zeAtCage, zeWalkSpeed);
            Coroutine chezWalk = null;
            if (chez != null)
            {
                chez.enabled = false;
                var t = chez.transform;
                // Not on Kruft's level (still down below): pop him in behind Kruft first.
                if (Mathf.Abs(t.position.y - y) > 1f)
                    t.position = new Vector3(player.transform.position.x - player.Facing * 1.5f, y, botZ);
                chezWalk = StartCoroutine(WalkBot(chez.GetComponent<FriendBot>(), new Vector3(cageX + chezAtCage, y, botZ), chezWalkSpeed, -1));
            }
            while (player.CutsceneWalking) yield return null;
            if (chezWalk != null) yield return chezWalk;
            player.SetFacing(1);
            yield return Wait(0.3f);
        }

        private static IEnumerator WalkBot(FriendBot bot, Vector3 target, float speed, int faceAfter)
        {
            if (bot == null) yield break;
            var t = bot.transform;
            bot.Face(target.x >= t.position.x ? 1 : -1);
            bot.Play("Walk");
            while ((t.position - target).sqrMagnitude > 0.0004f)
            {
                t.position = Vector3.MoveTowards(t.position, target, speed * Time.deltaTime);
                yield return null;
            }
            bot.Play("Idle");
            bot.Face(faceAfter);
        }

        private IEnumerator Fly(Vector3 target, int faceAfter)
        {
            var t = mackie.transform;
            mackie.Face(target.x >= t.position.x ? 1 : -1);
            mackie.Play("Walk");
            while ((t.position - target).sqrMagnitude > 0.0004f)
            {
                t.position = Vector3.MoveTowards(t.position, target, mackieSpeed * Time.deltaTime);
                yield return null;
            }
            mackie.Play("Idle");
            mackie.Face(faceAfter);
        }

        /// <summary>Mackie keeps pace beside Kruft as they walk off.</summary>
        private IEnumerator MackieTrails()
        {
            var t = mackie.transform;
            mackie.Face(walkDirection);
            mackie.Play("Walk");
            float offset = t.position.x - player.transform.position.x;
            while (true)
            {
                var p = t.position;
                p.x = player.transform.position.x + offset;
                t.position = p;
                yield return null;
            }
        }
    }
}
