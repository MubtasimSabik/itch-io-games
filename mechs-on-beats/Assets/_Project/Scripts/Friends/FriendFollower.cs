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
    /// player is past them, and pops back beside him if it falls too far behind. While a fight is on it keeps
    /// <see cref="fightDistance"/> from the player on its own side, at the back of the room (<see cref="hideZ"/>),
    /// trembling and facing him (developer 2026-12-03; it used to stay where the fight began). It never stands inside
    /// a background object (anything under a "Props" or "Cage_*" group): a spot inside one moves to the object's side,
    /// and to get past one it steps forward to walk in front of it, then backs off again. It comes back out when the
    /// fight is won.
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
        [Tooltip("How far from the player it keeps during a fight (developer 2026-12-03: 3 m).")]
        [SerializeField] private float fightDistance = 3f;
        [Tooltip("It only moves again once the player is this much nearer or further than Fight Distance.")]
        [SerializeField] private float fightSlack = 1f;
        [Tooltip("Room it keeps from a background object's side.")]
        [SerializeField] private float obstacleMargin = 0.35f;
        [Tooltip("Its body's half-width and half-depth, for keeping out of background objects.")]
        [SerializeField] private Vector2 bodyHalfSize = new Vector2(0.4f, 0.45f);
        [SerializeField] private float bodyHeight = 1.1f;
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
        private bool trembling;
        private float fightTargetX;
        private bool hasFightTarget;
        private readonly System.Collections.Generic.List<Renderer> obstacles = new System.Collections.Generic.List<Renderer>();

        private void Awake()
        {
            bot = GetComponent<FriendBot>();
            if (ground.value == 0) ground = LayerMask.GetMask("Ground", "OneWay");
        }

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            fights = FindObjectsByType<Encounter>(FindObjectsSortMode.None);
            GatherObstacles();
        }

        /// <summary>Background objects it must not stand in: renderers under any "Props" or "Cage_*" group.</summary>
        private void GatherObstacles()
        {
            obstacles.Clear();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.transform.IsChildOf(transform)) continue;
                for (var t = r.transform.parent; t != null; t = t.parent)
                {
                    if (t.name == "Props" || t.name.StartsWith("Cage_"))
                    {
                        obstacles.Add(r);
                        break;
                    }
                }
            }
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
                Cower(pos, playerPos, fight);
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

        /// <summary>
        /// Fight on: keep <see cref="fightDistance"/> from the player on its own side, at the back of the room, out of
        /// background objects, trembling while it stands; facing the player throughout.
        /// </summary>
        private void Cower(Vector3 pos, Vector3 playerPos, Encounter fight)
        {
            // The fight moved to another level (developer 2026-12-02: Chez climbs Stage 4's tower with Kruft).
            if (player.IsGrounded && Mathf.Abs(playerPos.y - pos.y) > levelGap)
            {
                levelApartFor += Time.deltaTime;
                if (levelApartFor >= levelFollowDelay)
                {
                    levelApartFor = 0f;
                    hasFightTarget = false;
                    JoinPlayerLevel(pos, playerPos);
                    return;
                }
            }
            else levelApartFor = 0f;

            if (!cowering)
            {
                cowering = true;
                stuckFor = 0f;
                hasFightTarget = false;
                var v = bot.Visual;
                if (v != null) visualRestPosition = v.localPosition;
            }
            Face(Mathf.Sign(playerPos.x - pos.x));

            float hide = HideZAt(pos);
            float dist = Mathf.Abs(playerPos.x - pos.x);
            bool spotOk = Mathf.Abs(dist - fightDistance) <= fightSlack && !BlockedAt(pos.x, pos.y, hide);
            // Standing at a good spot: stay. Otherwise (or still on the way) head for the 3 m spot, re-aimed each
            // frame so it tracks the player; it settles there rather than at the edge of the slack.
            bool arrived = !hasFightTarget || Mathf.Abs(fightTargetX - pos.x) <= 0.1f;
            fightTargetX = arrived && spotOk ? pos.x : FightSpot(pos, playerPos, hide, fight);
            hasFightTarget = true;

            float dx = fightTargetX - pos.x;
            bool moving = Mathf.Abs(dx) > 0.1f;
            // In the way at the back? Walk past in front of it (the front lane), then back off again.
            bool pathBlocked = moving && BlockedBetween(pos.x, fightTargetX, pos.y, hide);
            float wantZ = pathBlocked ? followZ : hide;
            float z = Mathf.MoveTowards(pos.z, wantZ, backOffSpeed * Time.deltaTime);
            float x = pos.x;
            float y = pos.y;
            // Only slide sideways once out of the objects' depth (or the way is clear), so it never cuts through one.
            if (moving && (!pathBlocked || z <= followZ + 0.3f))
            {
                float speed = Mathf.Abs(dx) > runBeyond ? runSpeed : walkSpeed;
                float nextX = pos.x + Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx), speed * Time.deltaTime);
                if (GroundAt(nextX, pos.y + 0.6f, out float gy) && Mathf.Abs(gy - pos.y) <= StepTolerance)
                {
                    x = nextX;
                    y = gy;
                }
                else fightTargetX = pos.x; // an edge or a step: stay on this floor
            }
            transform.position = new Vector3(x, y, z);

            bool still = Mathf.Abs(x - pos.x) < 0.0001f && Mathf.Abs(z - wantZ) < 0.01f;
            if (!still)
            {
                StopTremble();
                Play(Mathf.Abs(x - pos.x) > walkSpeed * 1.2f * Time.deltaTime ? "Run" : "Walk");
                return;
            }
            Play("Idle");
            Tremble();
        }

        /// <summary>
        /// Where to stand: <see cref="fightDistance"/> from the player on its own side (the other side if that's off
        /// the floor or outside the fight), moved to the nearer side of any background object there.
        /// </summary>
        private float FightSpot(Vector3 pos, Vector3 playerPos, float hide, Encounter fight)
        {
            float side = Mathf.Abs(pos.x - playerPos.x) > 0.3f ? Mathf.Sign(pos.x - playerPos.x) : -player.Facing;
            float min = float.NegativeInfinity, max = float.PositiveInfinity;
            if (fight != null)
            {
                fight.GetLockRange(out min, out max);
                min += 0.8f;
                max -= 0.8f;
            }
            for (int attempt = 0; attempt < 2; attempt++, side = -side)
            {
                float x = Mathf.Clamp(playerPos.x + side * fightDistance, min, max);
                x = OutOfObstacles(x, pos.y, hide, playerPos.x + side * fightDistance);
                if (Mathf.Abs(x - playerPos.x) < fightDistance - fightSlack) continue;
                if (!GroundAt(x, pos.y + 0.6f, out float gy) || Mathf.Abs(gy - pos.y) > StepTolerance) continue;
                return x;
            }
            return pos.x;
        }

        /// <summary>Nudges <paramref name="x"/> to whichever side of the object(s) there is nearer to <paramref name="ideal"/>.</summary>
        private float OutOfObstacles(float x, float feetY, float z, float ideal)
        {
            for (int pass = 0; pass < 4 && BlockedAt(x, feetY, z, out float left, out float right); pass++)
            {
                float toLeft = left - bodyHalfSize.x - obstacleMargin;
                float toRight = right + bodyHalfSize.x + obstacleMargin;
                x = Mathf.Abs(toLeft - ideal) <= Mathf.Abs(toRight - ideal) ? toLeft : toRight;
            }
            return x;
        }

        private bool BlockedAt(float x, float feetY, float z) => BlockedAt(x, feetY, z, out _, out _);

        /// <summary>Would its body at (<paramref name="x"/>, <paramref name="z"/>) overlap a background object? Returns the object's x span.</summary>
        private bool BlockedAt(float x, float feetY, float z, out float left, out float right)
        {
            left = right = x;
            bool hit = false;
            foreach (var r in obstacles)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.x > 30f) continue; // a backdrop-sized thing, not a prop
                if (b.max.y < feetY + 0.15f || b.min.y > feetY + bodyHeight) continue;
                if (b.max.z < z - bodyHalfSize.y || b.min.z > z + bodyHalfSize.y) continue;
                if (b.max.x < x - bodyHalfSize.x || b.min.x > x + bodyHalfSize.x) continue;
                if (!hit) { left = b.min.x; right = b.max.x; hit = true; }
                else { left = Mathf.Min(left, b.min.x); right = Mathf.Max(right, b.max.x); }
            }
            return hit;
        }

        /// <summary>Anything in the way at depth <paramref name="z"/> between the two x positions?</summary>
        private bool BlockedBetween(float fromX, float toX, float feetY, float z)
        {
            float a = Mathf.Min(fromX, toX), b = Mathf.Max(fromX, toX);
            for (float x = a; x < b; x += 0.25f)
                if (BlockedAt(x, feetY, z)) return true;
            return BlockedAt(b, feetY, z);
        }

        /// <summary>A quick jittery shake plus a little wobble, on smooth noise so it never loops visibly.</summary>
        private void Tremble()
        {
            var visual = bot.Visual;
            if (visual == null) return;
            trembling = true;
            float t = Time.time * trembleSpeed;
            float jx = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f;
            float jy = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f;
            visual.localPosition = visualRestPosition + new Vector3(jx, Mathf.Abs(jy) * 0.5f, 0f) * trembleAmount;
            // Re-set the plain facing first (so the wobble never accumulates), then tilt it.
            bot.Face(bot.Facing);
            visual.rotation = Quaternion.AngleAxis(jx * trembleTilt, Vector3.forward) * visual.rotation;
        }

        private void StopTremble()
        {
            if (!trembling) return;
            trembling = false;
            var visual = bot.Visual;
            if (visual != null) visual.localPosition = visualRestPosition;
            bot.Face(bot.Facing); // straightens the wobble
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
            hasFightTarget = false;
            StopTremble();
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
