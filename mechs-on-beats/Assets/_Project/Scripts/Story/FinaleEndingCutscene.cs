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
    /// good: her last words, then Mackie's cage bursts on the lift and Mackie flies down to Kruft, the three of them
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
            yield return Wait(breakDelay);

            Vector3 centre = mackie != null ? mackie.transform.position : transform.position;
            if (mackie != null) mackie.transform.SetParent(null, true);
            CageRescueCutscene.Break(cageParts, centre, cageLight, new Vector2(3f, 7f), 0.5f, breakSound);
            yield return Wait(0.6f);

            if (mackie != null)
            {
                float zeX = player.transform.position.x;
                int side = mackie.transform.position.x >= zeX ? 1 : -1;
                var target = new Vector3(zeX + side * mackieGap, player.transform.position.y + mackieHover, botZ);
                yield return Fly(target, -side);
            }
            yield return Wait(0.3f);

            yield return base.Run();

            // Home time.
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
