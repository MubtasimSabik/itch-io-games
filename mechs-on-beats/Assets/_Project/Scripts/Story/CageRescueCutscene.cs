using System.Collections;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Level;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Stage 2's rescue (developer script 2026-12-02), played by the StageDirector once Mike is beaten: Mike's last
    /// words, then the cage bursts
    /// apart (bars and lid fly off, bounce and shrink away like the punching bag's pieces), Chez steps out of it and he
    /// and Kruft walk to each other, then they talk. Controls are locked throughout. Afterwards Chez follows Kruft.
    /// </summary>
    public class CageRescueCutscene : LinesCutscene
    {
        [Tooltip("Played first, before the cage bursts (the beaten boss's last words: Mike \"So many socks..\").")]
        [SerializeField] private DialogueSequence bossLines;
        [SerializeField] private FriendBot chez;
        [Tooltip("Switched on when the scene ends: Chez follows Kruft from then on.")]
        [SerializeField] private FriendFollower follower;
        [Tooltip("Everything under these flies apart (the bars group, the lid...). Chez must not be under them.")]
        [SerializeField] private Transform[] cageParts = new Transform[0];
        [SerializeField] private Light cageLight;

        [Header("Break")]
        [SerializeField] private float breakDelay = 0.8f;
        [SerializeField] private Vector2 burstSpeed = new Vector2(3f, 7f);
        [SerializeField] private float shake = 0.5f;
        [SerializeField] private AudioClip breakSound;

        [Header("In front of the cage")]
        [Tooltip("Before the cage breaks, Kruft walks up to stand this far left of it (developer 2026-12-03).")]
        [SerializeField] private float zeAtCage = -1.6f;

        [Header("Meeting")]
        [Tooltip("Gap left between Kruft and Chez when they meet.")]
        [SerializeField] private float meetGap = 1.4f;
        [SerializeField] private float chezSpeed = 2.2f;
        [SerializeField] private float zeSpeed = 3f;

        protected override IEnumerator Run()
        {
            if (bossLines != null) yield return Say(bossLines, ZeTalks);
            // Kruft walks up in front of the cage first, then it breaks.
            if (chez != null)
            {
                player.CutsceneWalkTo(chez.transform.position.x + zeAtCage, zeSpeed);
                while (player.CutsceneWalking) yield return null;
                player.SetFacing(chez.transform.position.x >= player.transform.position.x ? 1 : -1);
            }
            yield return Wait(breakDelay);
            BreakCage();
            yield return Wait(0.6f);

            // Meet in the middle, on the play plane (Chez steps forward out of the cage, which sat behind it).
            float zeX = player.transform.position.x;
            float chezX = chez != null ? chez.transform.position.x : zeX + 3f;
            int side = chezX >= zeX ? 1 : -1;
            float mid = (zeX + chezX) * 0.5f;
            float zeTarget = mid - side * meetGap * 0.5f;
            float chezTarget = mid + side * meetGap * 0.5f;
            player.CutsceneWalkTo(zeTarget, zeSpeed);
            if (chez != null) yield return WalkChez(chezTarget, -side);
            while (player.CutsceneWalking) yield return null;

            yield return base.Run();
            if (follower != null) follower.enabled = true;
        }

        private IEnumerator WalkChez(float x, int faceAfter)
        {
            var t = chez.transform;
            chez.Face(x >= t.position.x ? 1 : -1);
            chez.Play("Walk");
            var target = new Vector3(x, t.position.y, 0f);
            while ((t.position - target).sqrMagnitude > 0.0004f)
            {
                t.position = Vector3.MoveTowards(t.position, target, chezSpeed * Time.deltaTime);
                yield return null;
            }
            chez.Play("Idle");
            chez.Face(faceAfter);
        }

        private void BreakCage()
        {
            Vector3 centre = chez != null ? chez.transform.position : transform.position;
            Break(cageParts, centre, cageLight, burstSpeed, shake, breakSound);
        }

        /// <summary>
        /// Bursts every renderer under <paramref name="parts"/> away from <paramref name="centre"/> (they bounce and shrink
        /// away), puts the light out, shakes the screen, plays the sound. Whoever is caged must not be under the parts.
        /// </summary>
        public static void Break(Transform[] parts, Vector3 centre, Light light, Vector2 burstSpeed, float shake, AudioClip sound)
        {
            var debris = new GameObject("CageDebris").AddComponent<BreakDebris>();
            debris.Setup(LayerMask.GetMask("Ground", "OneWay"), 20f, 0.35f, 1.5f, 0.6f);
            foreach (var root in parts)
            {
                if (root == null) continue;
                // Collect first: Add() reparents each piece.
                var pieces = root.GetComponentsInChildren<Renderer>();
                foreach (var r in pieces)
                {
                    var piece = r.transform;
                    Vector3 away = piece.position - centre;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                    away.Normalize();
                    float speed = Random.Range(burstSpeed.x, burstSpeed.y);
                    var velocity = new Vector3(away.x * speed, Random.Range(4f, 7f), away.z * speed * 0.4f);
                    debris.Add(piece, velocity, Random.insideUnitSphere * 540f);
                }
            }
            if (light != null) light.enabled = false;
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(shake);
            if (sound != null) AudioSource.PlayClipAtPoint(sound, centre, Core.GameSettings.FxVolume);
        }
    }
}
