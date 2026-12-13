using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Side-on follow camera (hand-rolled instead of Cinemachine). On top of an eased
    /// follow clamped to the arena it does:
    /// - <b>Framing</b>: where the target sits on screen (x &lt; 0 moves the view left of him).
    /// - <b>Lead</b>: shows more room in front of the player's facing even standing still, plus velocity look-ahead.
    /// - <b>Calm jumps</b>: in the air the height only follows past a band above/below, so jumps don't bob the view.
    /// - <b>Combat framing</b>: with an aware enemy close, drifts towards it and pulls back to keep both in frame.
    /// - <b>Punch-in</b>: a quick, small zoom-in on on-beat hits and finishers (unscaled time, through hit-stop).
    /// Runs in edit mode too (no smoothing or effects), so framing tweaks show in the Scene/Game view and stay.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("Camera position relative to the target (z is the distance from the play plane).")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 3f, -18f);
        [SerializeField] private float smoothTimeX = 0.12f;
        [SerializeField] private float smoothTimeY = 0.25f;

        [Header("Framing")]
        [Tooltip("Moves the view: x < 0 = view further left (the player sits right of centre), y > 0 = higher.")]
        [SerializeField] private Vector2 framing = Vector2.zero;
        [Tooltip("Metres of extra room shown in front of the player's facing, even standing still.")]
        [SerializeField] private float facingLead = 1.0f;
        [SerializeField] private float facingLeadSmoothTime = 0.7f;

        [Header("Look-ahead (moving)")]
        [Tooltip("How far ahead of the target to look at full speed.")]
        [SerializeField] private float lookAhead = 2.5f;
        [SerializeField] private float lookAheadSpeedForFull = 9f;
        [SerializeField] private float lookAheadSmoothTime = 0.4f;

        [Header("Jumps")]
        [Tooltip("In the air the camera height holds until the player rises this far above where it was...")]
        [SerializeField] private float airRiseBand = 2.2f;
        [Tooltip("...or drops this far below it (falls follow sooner).")]
        [SerializeField] private float airFallBand = 0.8f;

        [Header("Combat framing")]
        [Tooltip("An aware enemy within this many metres (sideways) is framed with the player.")]
        [SerializeField] private float combatRange = 7f;
        [Tooltip("How far the view drifts towards that enemy (0 = not at all, 0.5 = the midpoint).")]
        [SerializeField, Range(0f, 0.5f)] private float combatBias = 0.3f;
        [Tooltip("Extra camera distance at the edge of combat range (both stay in frame).")]
        [SerializeField] private float combatPullBack = 2.5f;
        [SerializeField] private float combatSmoothTime = 0.6f;

        [Header("Punch-in")]
        [Tooltip("Metres the camera darts in on an on-beat hit or a finisher (0 = off).")]
        [SerializeField] private float punchIn = 0.7f;
        [SerializeField] private float punchInTime = 0.22f;

        [Header("Zoom (cutscenes)")]
        [Tooltip("How quickly a scripted zoom (SetZoom) eases in and out.")]
        [SerializeField] private float zoomSmoothTime = 0.9f;

        [Header("Dialogue")]
        [Tooltip("Metres the camera eases down while a dialogue box is on screen, so the speakers stand above the box " +
                 "(0 = off). Allowed past the height clamp.")]
        [SerializeField] private float dialogueDrop = 0f;
        [SerializeField] private float dialogueSmoothTime = 0.5f;
        [Tooltip("Seconds the drop holds after a box closes, so a short gap between two talks doesn't bob the camera.")]
        [SerializeField] private float dialogueHold = 0.4f;

        [Header("Arena bounds (world X/Y the view must stay inside)")]
        [SerializeField] private float arenaMinX = -20.5f;
        [SerializeField] private float arenaMaxX = 20.5f;
        [SerializeField] private float minY = 4f;
        [SerializeField] private float maxY = 14f;

        private Camera cam;
        private Rigidbody targetBody;
        private PlayerController targetPlayer;
        private float currentLookAhead, lookAheadVelocity;
        private float currentLead, leadVelocity;
        private float combatX, combatXVelocity;
        private float pullBack, pullBackVelocity;
        private float anchorY;
        private float punchTimer;
        private float zoom, zoomTarget, zoomVelocity;
        private Vector2 shot, shotTarget, shotVelocity;
        private float dialogue, dialogueVelocity, dialogueSeenAt = -100f;
        private Vector3 followVelocity;
        // Smoothed position kept separately so shake never feeds back into the follow smoothing.
        private Vector3 followPosition;
        private Quaternion baseRotation;

        /// <summary>Follow something else without snapping: the camera eases over (cutscenes framing the action).</summary>
        public void Retarget(Transform newTarget)
        {
            target = newTarget;
            CacheTarget();
        }

        /// <summary>
        /// Moves the camera <paramref name="metresCloser"/> to the play plane (0 = normal), easing there; instant snaps.
        /// Closer also narrows the view, so the arena clamp lets it frame things nearer the walls.
        /// </summary>
        public void SetZoom(float metresCloser, bool instant = false) => SetShot(metresCloser, Vector2.zero, instant);

        /// <summary>
        /// A cutscene shot: <paramref name="metresCloser"/> zoom plus a framing <paramref name="shift"/> (x moves the view,
        /// kept inside the arena walls; y moves the camera height, allowed past the height clamp). Zero/zero = back
        /// to normal. Eases there unless <paramref name="instant"/>.
        /// </summary>
        public void SetShot(float metresCloser, Vector2 shift, bool instant = false)
        {
            zoomTarget = metresCloser;
            shotTarget = shift;
            if (!instant) return;
            zoom = metresCloser;
            shot = shift;
            zoomVelocity = 0f;
            shotVelocity = Vector2.zero;
            if (target != null && Application.isPlaying) followPosition = transform.position = Desired();
        }

        public float ArenaMinX => arenaMinX;
        public float ArenaMaxX => arenaMaxX;

        /// <summary>
        /// Moves the side walls the view must stay inside (a stage fight locks the view to its arena, then restores
        /// it). The follow smoothing eases the camera to the new limits.
        /// </summary>
        public void SetArenaX(float minX, float maxX)
        {
            arenaMinX = minX;
            arenaMaxX = maxX;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            CacheTarget();
            if (target == null) return;
            anchorY = target.position.y;
            currentLead = targetPlayer != null ? targetPlayer.Facing * facingLead : 0f; // start settled
            followPosition = transform.position = Desired();
        }

        private void CacheTarget()
        {
            targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
            targetPlayer = target != null ? target.GetComponent<PlayerController>() : null;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            baseRotation = transform.rotation;
            if (!Application.isPlaying) return;
            followPosition = transform.position;
            SetTarget(target);
        }

        private void OnEnable()
        {
            if (Application.isPlaying) GameEvents.OnHit += OnHit;
        }

        private void OnDisable()
        {
            if (Application.isPlaying) GameEvents.OnHit -= OnHit;
        }

        private void OnHit(DamageInfo info)
        {
            if (punchIn <= 0f || info.Blocked || targetPlayer == null || info.Attacker == null) return;
            if (info.Attacker.GetComponentInParent<PlayerController>() != targetPlayer) return;
            if (info.OnBeat || info.Finisher) punchTimer = punchInTime;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (!Application.isPlaying)
            {
                // Edit-mode preview: sit where play would start, so framing tweaks are visible and kept.
                if (targetBody == null && targetPlayer == null) CacheTarget();
                anchorY = target.position.y;
                currentLead = targetPlayer != null ? targetPlayer.Facing * facingLead : 0f;
                Vector3 preview = Desired();
                if ((transform.position - preview).sqrMagnitude > 1e-6f) transform.position = preview;
                return;
            }

            float dt = Time.deltaTime;
            float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
            float wanted = Mathf.Clamp(vx / lookAheadSpeedForFull, -1f, 1f) * lookAhead;
            currentLookAhead = Mathf.SmoothDamp(currentLookAhead, wanted, ref lookAheadVelocity, lookAheadSmoothTime);
            float lead = targetPlayer != null ? targetPlayer.Facing * facingLead : 0f;
            currentLead = Mathf.SmoothDamp(currentLead, lead, ref leadVelocity, facingLeadSmoothTime);

            UpdateAnchorY();
            UpdateCombatFraming();
            if (punchTimer > 0f) punchTimer = Mathf.Max(0f, punchTimer - Time.unscaledDeltaTime);
            zoom = Mathf.SmoothDamp(zoom, zoomTarget, ref zoomVelocity, zoomSmoothTime);
            shot = Vector2.SmoothDamp(shot, shotTarget, ref shotVelocity, zoomSmoothTime);
            if (DialogueSignal.OnScreen) dialogueSeenAt = Time.unscaledTime;
            float dialogueTarget = Time.unscaledTime - dialogueSeenAt <= dialogueHold ? dialogueDrop : 0f;
            dialogue = Mathf.SmoothDamp(dialogue, dialogueTarget, ref dialogueVelocity, dialogueSmoothTime,
                Mathf.Infinity, Time.unscaledDeltaTime);

            Vector3 desired = Desired();
            Vector3 pos = followPosition;
            pos.x = Mathf.SmoothDamp(pos.x, desired.x, ref followVelocity.x, smoothTimeX);
            pos.y = Mathf.SmoothDamp(pos.y, desired.y, ref followVelocity.y, smoothTimeY);
            pos.z = Mathf.SmoothDamp(pos.z, desired.z, ref followVelocity.z, smoothTimeY);
            followPosition = pos;

            // The punch-in is applied after smoothing so it snaps in and eases out (ease-out curve).
            float punch = punchInTime > 0f ? punchIn * Mathf.Pow(punchTimer / punchInTime, 2f) : 0f;
            var shake = ScreenShake.Instance;
            Vector3 final = pos + Vector3.forward * punch;
            if (shake != null)
            {
                transform.position = final + shake.Offset;
                transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, shake.Roll);
            }
            else
            {
                transform.position = final;
            }
        }

        /// <summary>The height the camera frames: follows on the ground, holds through jumps within a band.</summary>
        private void UpdateAnchorY()
        {
            float y = target.position.y;
            bool airborne = targetPlayer != null && !targetPlayer.IsGrounded && !targetPlayer.InCutscene;
            if (!airborne) anchorY = y;
            else if (y > anchorY + airRiseBand) anchorY = y - airRiseBand;
            else if (y < anchorY - airFallBand) anchorY = y + airFallBand;
        }

        /// <summary>Drift towards and pull back for the nearest aware enemy in range (players only, not in cutscenes).</summary>
        private void UpdateCombatFraming()
        {
            float wantX = 0f, wantPull = 0f;
            if (targetPlayer != null && !targetPlayer.InCutscene)
            {
                float px = target.position.x, best = combatRange;
                for (int i = 0; i < EnemyController.Active.Count; i++)
                {
                    var e = EnemyController.Active[i];
                    if (e == null || !e.Aware || e.IsDead) continue;
                    Vector3 ep = e.transform.position;
                    float dx = ep.x - px;
                    if (Mathf.Abs(dx) > best || Mathf.Abs(ep.y - target.position.y) > 4f) continue;
                    best = Mathf.Abs(dx);
                    wantX = dx * combatBias;
                    wantPull = combatPullBack * Mathf.Clamp01(Mathf.Abs(dx) / combatRange);
                }
            }
            combatX = Mathf.SmoothDamp(combatX, wantX, ref combatXVelocity, combatSmoothTime);
            pullBack = Mathf.SmoothDamp(pullBack, wantPull, ref pullBackVelocity, combatSmoothTime);
        }

        private Vector3 Desired()
        {
            Vector3 p = new Vector3(target.position.x, anchorY, target.position.z) + offset;
            p.x += framing.x + currentLookAhead + currentLead + combatX + shot.x;
            p.y += framing.y;
            p.z += zoom - pullBack;

            // Half the visible width at the play plane, from the perspective frustum (wider when pulled back).
            if (cam == null) cam = GetComponent<Camera>();
            float distance = Mathf.Max(1f, Mathf.Abs(offset.z) + pullBack - zoom);
            float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect;
            float lo = arenaMinX + halfWidth;
            float hi = arenaMaxX - halfWidth;
            p.x = lo < hi ? Mathf.Clamp(p.x, lo, hi) : (arenaMinX + arenaMaxX) * 0.5f;
            p.y = Mathf.Clamp(p.y, minY, maxY) + shot.y - dialogue;
            return p;
        }
    }
}
