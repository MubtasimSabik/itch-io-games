using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Side-on follow camera: eases toward the target with a little look-ahead in the direction of travel,
    /// and clamps so the view never shows past the arena walls. Runs in LateUpdate after the
    /// interpolated Rigidbody has moved.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("Camera position relative to the target (z is the distance from the play plane).")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 3f, -18f);
        [SerializeField] private float smoothTimeX = 0.12f;
        [SerializeField] private float smoothTimeY = 0.25f;

        [Header("Look-ahead")]
        [Tooltip("How far ahead of the target to look at full speed.")]
        [SerializeField] private float lookAhead = 2.5f;
        [SerializeField] private float lookAheadSpeedForFull = 9f;
        [SerializeField] private float lookAheadSmoothTime = 0.4f;

        [Header("Arena bounds (world X/Y the view must stay inside)")]
        [SerializeField] private float arenaMinX = -20.5f;
        [SerializeField] private float arenaMaxX = 20.5f;
        [SerializeField] private float minY = 4f;
        [SerializeField] private float maxY = 14f;

        private Camera cam;
        private Rigidbody targetBody;
        private float currentLookAhead;
        private float lookAheadVelocity;
        private Vector3 followVelocity;
        // Smoothed position kept separately so shake never feeds back into the follow smoothing.
        private Vector3 followPosition;
        private Quaternion baseRotation;

        /// <summary>Follow something else without snapping: the camera eases over (cutscenes framing the action).</summary>
        public void Retarget(Transform newTarget)
        {
            target = newTarget;
            targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
            if (target != null) followPosition = transform.position = Desired();
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            baseRotation = transform.rotation;
            followPosition = transform.position;
            SetTarget(target);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
            float wanted = Mathf.Clamp(vx / lookAheadSpeedForFull, -1f, 1f) * lookAhead;
            currentLookAhead = Mathf.SmoothDamp(currentLookAhead, wanted, ref lookAheadVelocity, lookAheadSmoothTime);

            Vector3 desired = Desired();
            Vector3 pos = followPosition;
            pos.x = Mathf.SmoothDamp(pos.x, desired.x, ref followVelocity.x, smoothTimeX);
            pos.y = Mathf.SmoothDamp(pos.y, desired.y, ref followVelocity.y, smoothTimeY);
            pos.z = desired.z;
            followPosition = pos;

            var shake = ScreenShake.Instance;
            if (shake != null)
            {
                transform.position = pos + shake.Offset;
                transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, shake.Roll);
            }
            else
            {
                transform.position = pos;
            }
        }

        private Vector3 Desired()
        {
            Vector3 p = target.position + offset;
            p.x += currentLookAhead;

            // Half the visible width at the play plane, from the perspective frustum.
            if (cam == null) cam = GetComponent<Camera>();
            float distance = Mathf.Abs(offset.z);
            float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect;
            float lo = arenaMinX + halfWidth;
            float hi = arenaMaxX - halfWidth;
            p.x = lo < hi ? Mathf.Clamp(p.x, lo, hi) : (arenaMinX + arenaMaxX) * 0.5f;
            p.y = Mathf.Clamp(p.y, minY, maxY);
            return p;
        }
    }
}
