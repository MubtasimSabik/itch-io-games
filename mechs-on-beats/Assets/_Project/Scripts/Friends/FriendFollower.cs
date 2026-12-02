using System.Collections;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Friends
{
    /// <summary>
    /// A rescued friend bot tagging along (developer design 2026-12-02: Chez follows Kruft and hides during fights).
    /// Moved by script (no physics body, so it never blocks anyone): it trails <see cref="followDistance"/> behind
    /// the player just behind the play plane, walks or runs to keep up, hops up/down steps and across chasms once the
    /// player is past them, and pops back beside him if it falls too far behind. While a fight is on it stays where it
    /// is, backs away from the camera to the back of the room (<see cref="hideZ"/>) and trembles there, facing the
    /// fight (developer 2026-12-02: running to a corner looked like running around); it comes back out when it's won.
    /// Enable it when the friend joins (Stage 2's rescue does); leave it on in later stages.
    /// </summary>
    [RequireComponent(typeof(FriendBot))]
    public class FriendFollower : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        [Header("Following")]
        [SerializeField] private float followDistance = 1.8f;
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 7.5f;
        [Tooltip("Runs instead of walking when further than this from its spot.")]
        [SerializeField] private float runBeyond = 4f;
        [Tooltip("Depth it walks at (0 = the play plane; a little behind keeps it from covering the player).")]
        [SerializeField] private float followZ = 0.6f;
        [Tooltip("Further than this behind (or lost below) and it reappears behind the player.")]
        [SerializeField] private float catchUpDistance = 22f;

        [Header("Hopping")]
        [SerializeField] private float hopTime = 0.55f;
        [SerializeField] private float hopHeight = 1.4f;
        [Tooltip("Widest gap it will hop.")]
        [SerializeField] private float maxHop = 9f;
        [SerializeField] private LayerMask ground;

        [Header("Hiding during fights")]
        [Tooltip("Depth it backs off to (the back of the room; the floor ends at z 3).")]
        [SerializeField] private float hideZ = 2.4f;
        [Tooltip("Depth it backs off to on a one-way platform (the kit slabs end at z ~1.3; further back it would float).")]
        [SerializeField] private float platformHideZ = 1.0f;
        [Tooltip("A fight on another level (Stage 4's tower): once the player has stood this much higher or lower for " +
                 "Level Follow Delay seconds, it hops (or pops) up/down to him, then hides there.")]
        [SerializeField] private float levelGap = 2.5f;
        [SerializeField] private float levelFollowDelay = 0.6f;
        [SerializeField] private float backOffSpeed = 2f;
        [Tooltip("How far it shakes while cowering (metres).")]
        [SerializeField] private float trembleAmount = 0.035f;
        [Tooltip("Shakes per second, roughly.")]
        [SerializeField] private float trembleSpeed = 7f;
        [Tooltip("Side-to-side wobble while cowering (degrees).")]
        [SerializeField] private float trembleTilt = 4f;

        private const float StepTolerance = 0.3f;
        [Tooltip("Seconds it may be stuck (a wall too tall to hop) before it pops in behind the player.")]
        [SerializeField] private float stuckTime = 1f;
        private float stuckFor;
        private float levelApartFor;
        private FriendBot bot;
        private Encounter[] fights;
        private string currentState = "Idle";
        private bool hopping;
        private bool cowering;
        private Vector3 visualRestPosition;

        private void Awake()
        {
            bot = GetComponent<FriendBot>();
            if (ground.value == 0) ground = LayerMask.GetMask("Ground", "OneWay");
        }

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            fights = FindObjectsByType<Encounter>(FindObjectsSortMode.None);
        }

        private void OnEnable() => hopping = false;

        private void Update()
        {
            if (player == null || hopping) return;
            Vector3 pos = transform.position;
            Vector3 playerPos = player.transform.position;

            var fight = CurrentFight();
            if (fight != null)
            {
                Cower(pos, playerPos);
                return;
            }
            if (cowering) StopCowering();

            // Lost (fell behind, stuck under a wall, the player respawned elsewhere): reappear behind him.
            if (Mathf.Abs(playerPos.x - pos.x) > catchUpDistance || pos.y < playerPos.y - 8f || stuckFor > stuckTime)
            {
                stuckFor = 0f;
                if (player.IsGrounded) PopBehindPlayer(playerPos);
                return;
            }

            float targetX = playerPos.x - player.Facing * followDistance;
            float targetZ = followZ;

            float dx = targetX - pos.x;
            float speed = Mathf.Abs(dx) > runBeyond ? runSpeed : walkSpeed;
            float step = Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx), speed * Time.deltaTime);
            bool moving = Mathf.Abs(dx) > 0.15f;
            float z = Mathf.MoveTowards(pos.z, targetZ, 2.5f * Time.deltaTime);

            if (moving)
            {
                float nextX = pos.x + step;
                // Feet-level check: platforms overhead aren't ground for walking.
                if (GroundAt(nextX, pos.y + 0.6f, out float gy) && Mathf.Abs(gy - pos.y) <= StepTolerance)
                {
                    stuckFor = 0f;
                    transform.position = new Vector3(nextX, gy, z);
                    Face(dx);
                    Play(speed > walkSpeed ? "Run" : "Walk");
                    return;
                }
                // A step up/down or a gap: hop to the next ground towards the target (gaps only once the player is
                // across, so it waits at the edge rather than leading him into one).
                if (FindLanding(pos, Mathf.Sign(dx), targetX, out Vector3 landing))
                {
                    stuckFor = 0f;
                    StartCoroutine(Hop(pos, new Vector3(landing.x, landing.y, z)));
                    return;
                }
                // Can't go on. Waiting at a gap's edge for the player is fine; being blocked while he's past it isn't.
                bool playerPast = (playerPos.x - pos.x) * Mathf.Sign(dx) > 1f;
                stuckFor = playerPast ? stuckFor + Time.deltaTime : 0f;
            }
            else stuckFor = 0f;

            transform.position = new Vector3(pos.x, pos.y, z);
            Play("Idle");
            Face(Mathf.Sign(playerPos.x - pos.x));
        }

        /// <summary>Fight on: stay at this x, back off to the back of the room, then tremble facing the fight.</summary>
        private void Cower(Vector3 pos, Vector3 playerPos)
        {
            // The fight moved to another level (developer 2026-12-02: Chez climbs Stage 4's tower with Kruft).
            if (player.IsGrounded && Mathf.Abs(playerPos.y - pos.y) > levelGap)
            {
                levelApartFor += Time.deltaTime;
                if (levelApartFor >= levelFollowDelay)
                {
                    levelApartFor = 0f;
                    JoinPlayerLevel(pos, playerPos);
                    return;
                }
            }
            else levelApartFor = 0f;

            var visual = bot.Visual;
            if (!cowering)
            {
                cowering = true;
                stuckFor = 0f;
                if (visual != null)
                    visualRestPosition = visual.localPosition;
            }
            Face(Mathf.Sign(playerPos.x - pos.x));
            float hide = HideZAt(pos);
            float z = Mathf.MoveTowards(pos.z, hide, backOffSpeed * Time.deltaTime);
            transform.position = new Vector3(pos.x, pos.y, z);
            if (Mathf.Abs(z - hide) > 0.01f)
            {
                Play("Walk"); // backing away
                return;
            }
            Play("Idle");
            if (visual == null) return;
            // Trembling: a quick jittery shake plus a little wobble, on smooth noise so it never loops visibly.
            float t = Time.time * trembleSpeed;
            float jx = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f;
            float jy = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f;
            visual.localPosition = visualRestPosition + new Vector3(jx, Mathf.Abs(jy) * 0.5f, 0f) * trembleAmount;
            // Re-set the plain facing first (so the wobble never accumulates), then tilt it.
            bot.Face(bot.Facing);
            visual.rotation = Quaternion.AngleAxis(jx * trembleTilt, Vector3.forward) * visual.rotation;
        }

        /// <summary>Hops (near) or pops (far) to just behind the player on the level he's fighting on.</summary>
        private void JoinPlayerLevel(Vector3 pos, Vector3 playerPos)
        {
            if (cowering) StopCowering();
            float bx = playerPos.x - player.Facing * followDistance;
            float y = playerPos.y;
            if (GroundAt(bx, playerPos.y + 1f, out float gy) && Mathf.Abs(gy - playerPos.y) < 1f) y = gy;
            else bx = playerPos.x;
            var to = new Vector3(bx, y, followZ);
            if (Mathf.Abs(bx - pos.x) <= maxHop) StartCoroutine(Hop(pos, to));
            else
            {
                transform.position = to;
                Play("Idle");
            }
        }

        /// <summary>Back of the room on solid floors; just behind the play plane on a one-way slab.</summary>
        private float HideZAt(Vector3 pos)
        {
            if (Physics.Raycast(new Vector3(pos.x, pos.y + 0.5f, 0f), Vector3.down, out RaycastHit hit, 1.5f, ground,
                    QueryTriggerInteraction.Ignore) && hit.collider.gameObject.layer == LayerMask.NameToLayer("OneWay"))
                return platformHideZ;
            return hideZ;
        }

        private void StopCowering()
        {
            cowering = false;
            var visual = bot.Visual;
            if (visual != null) visual.localPosition = visualRestPosition;
            bot.Face(bot.Facing); // straightens the wobble
        }

        private void PopBehindPlayer(Vector3 playerPos)
        {
            float bx = playerPos.x - player.Facing * followDistance;
            if (GroundAt(bx, playerPos.y + 1f, out float gy) && Mathf.Abs(gy - playerPos.y) < 1f)
                transform.position = new Vector3(bx, gy, followZ);
            else
                transform.position = new Vector3(playerPos.x, playerPos.y, followZ);
            Play("Idle");
        }

        private Encounter CurrentFight()
        {
            if (fights == null) return null;
            foreach (var f in fights)
                if (f != null && f.Fighting) return f;
            return null;
        }

        private bool FindLanding(Vector3 from, float dir, float targetX, out Vector3 landing)
        {
            for (float d = 0.5f; d <= maxHop; d += 0.25f)
            {
                float x = from.x + dir * d;
                if ((targetX - x) * dir < -0.5f) break; // don't hop past where it's going
                if (!GroundAt(x, from.y + 3.5f, out float gy)) continue;
                // A gap was crossed if anything between had no ground: only hop it if the target is beyond it.
                landing = new Vector3(x + dir * 0.3f, gy, from.z);
                if (d > 0.6f && (targetX - x) * dir < 0f) break;
                return true;
            }
            landing = default;
            return false;
        }

        private bool GroundAt(float x, float fromY, out float y)
        {
            if (Physics.Raycast(new Vector3(x, fromY, 0f), Vector3.down, out RaycastHit hit, 12f, ground,
                    QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
            return false;
        }

        private IEnumerator Hop(Vector3 from, Vector3 to)
        {
            hopping = true;
            Face(to.x - from.x);
            Play("Jump");
            float peak = Mathf.Max(from.y, to.y) + hopHeight;
            for (float t = 0f; t < hopTime; t += Time.deltaTime)
            {
                float k = t / hopTime;
                float y = Mathf.Lerp(Mathf.Lerp(from.y, peak, k), Mathf.Lerp(peak, to.y, k), k);
                transform.position = new Vector3(Mathf.Lerp(from.x, to.x, k), y, Mathf.Lerp(from.z, to.z, k));
                yield return null;
            }
            transform.position = to;
            Play("Idle");
            hopping = false;
        }

        private void Face(float dx)
        {
            if (Mathf.Abs(dx) < 0.01f) return;
            int dir = dx > 0f ? 1 : -1;
            if (bot.Facing != dir) bot.Face(dir);
        }

        private void Play(string state)
        {
            if (state == currentState) return;
            currentState = state;
            bot.Play(state);
        }
    }
}
