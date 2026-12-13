using UnityEngine;

namespace Player
{
    /// <summary>
    /// Ledge climbing. Two boxes in front of the player decide when a ledge can be grabbed:
    /// the green box (at hand height) must touch ground or a basic barrier, and the red box
    /// just above it must be empty. The ledge is locked in when the grab starts; the player
    /// hangs there while PlayerAnimations plays the climb clip, which calls ChangePosition()
    /// once at the end to put the player on top.
    /// </summary>
    public class PlayerLedgeGrab : MonoBehaviour
    {
        public float redXOffset, redYOffset, redXSize, redYSize, greenXOffset, greenYOffset, greenXSize, greenYSize;
        public LayerMask groundMask;
        public LayerMask basicBarrier;

        // Where the player lands relative to the ledge: forward from the hang point, and above the surface.
        const float ClimbOffsetX = 4f;
        const float ClimbOffsetY = 5.8f;
        // The landing spot is at least this far past the wall face, so a grab from further out doesn't
        // put the player down on the very edge.
        const float MinLandingPastFace = 1f;
        // Downward rays spread across the green box, from the player's side outwards, to find the ledge top.
        const int SurfaceProbes = 6;
        const float SurfaceProbeInset = 0.05f;

        private Rigidbody2D _playerBody;
        private float _startingGravity;

        // The grabbed ledge. Points are stored in the ledge's local space so a moving ledge carries them along.
        private Collider2D _ledge;
        private Vector2 _ledgeSurfaceLocal;
        private Vector2 _hangLocal;
        private Vector2 _faceLocal;
        private bool _hasFace;
        private float _facing;

        void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _startingGravity = _playerBody.gravityScale;
        }

        void Update()
        {
            if (!PlayerVariables.IsGrabbing && !PlayerVariables.IsDead)
            {
                TryStartGrab();
            }

            if (PlayerVariables.IsGrabbing)
            {
                PlayerVariables.IsWalking = false;
                _playerBody.linearVelocity = Vector2.zero;
                _playerBody.gravityScale = 0f;
                HoldOnLedge();
            }
        }

        private void TryStartGrab()
        {
            var ledgeMask = groundMask | basicBarrier;
            var redBox = Physics2D.OverlapBox(RedBoxCenter(), new Vector2(redXSize, redYSize), 0f, ledgeMask);
            var greenBox = Physics2D.OverlapBox(GreenBoxCenter(), new Vector2(greenXSize, greenYSize), 0f, ledgeMask);
            if (!greenBox || redBox) return;

            _facing = transform.localScale.x > 0 ? 1f : -1f;
            FindLedgeSurface(greenBox, out _ledge, out var surface);
            var ledgeTransform = _ledge.transform;
            _ledgeSurfaceLocal = ledgeTransform.InverseTransformPoint(surface);
            _hangLocal = ledgeTransform.InverseTransformPoint(transform.position);

            // The wall face just under the ledge top: a short sideways ray from the player.
            var reach = Mathf.Abs(greenXOffset * transform.localScale.x) + greenXSize;
            var face = Physics2D.Raycast(new Vector2(transform.position.x, surface.y - 0.1f), Vector2.right * _facing, reach, ledgeMask);
            _hasFace = face.collider == _ledge;
            if (_hasFace) _faceLocal = ledgeTransform.InverseTransformPoint(face.point);

            PlayerVariables.IsGrabbing = true;
        }

        // Keeps the player at the grab point. Moving platforms and elevators push the player around with
        // their own scripts; without this the ledge could drift out of reach before the climb finished.
        private void HoldOnLedge()
        {
            if (_ledge == null) return;
            Vector2 hang = _ledge.transform.TransformPoint(_hangLocal);
            _playerBody.position = hang;
            transform.position = hang;
        }

        public void ChangePosition()
        {
            // The ledge can disappear mid-climb (a laser destroys a barrier): just let go.
            if (_ledge != null)
            {
                var ledgeTransform = _ledge.transform;
                Vector2 surface = ledgeTransform.TransformPoint(_ledgeSurfaceLocal);
                Vector2 hang = ledgeTransform.TransformPoint(_hangLocal);
                var ledgeBit = 1 << _ledge.gameObject.layer;

                Vector2? landing = null;
                if ((ledgeBit & groundMask.value) != 0)
                {
                    var forward = ClimbOffsetX;
                    if (_hasFace)
                    {
                        Vector2 face = ledgeTransform.TransformPoint(_faceLocal);
                        forward = Mathf.Max(forward, (face.x - hang.x) * _facing + MinLandingPastFace);
                    }
                    landing = new Vector2(hang.x + forward * _facing, surface.y + ClimbOffsetY);
                }
                else if ((ledgeBit & basicBarrier.value) != 0)
                {
                    landing = new Vector2(_ledge.bounds.center.x, surface.y + ClimbOffsetY);
                }

                if (landing.HasValue)
                {
                    _playerBody.position = landing.Value;
                    transform.position = landing.Value;
                }
            }

            _ledge = null;
            _playerBody.gravityScale = _startingGravity;
            PlayerVariables.IsGrabbing = false;
        }

        /// <summary>
        /// Finds the top of the grabbed ledge with short rays cast down through the red and green boxes,
        /// stepping across the green box from the player's side outwards; the first hit is the ledge top
        /// nearest its edge. Collider bounds can't be used for the height: ground is often one long
        /// EdgeCollider2D, and its bounds top is the highest point of the whole edge, which used to snap the
        /// player far above the ledge.
        /// </summary>
        private void FindLedgeSurface(Collider2D grabbed, out Collider2D ledge, out Vector2 surface)
        {
            var ledgeMask = groundMask | basicBarrier;
            var green = GreenBoxCenter();
            var top = RedBoxCenter().y + redYSize * 0.5f;
            var bottom = green.y - greenYSize * 0.5f;
            var nearX = green.x - _facing * (greenXSize * 0.5f - SurfaceProbeInset);
            var farX = green.x + _facing * (greenXSize * 0.5f - SurfaceProbeInset);

            for (var i = 0; i < SurfaceProbes; i++)
            {
                var probeX = Mathf.Lerp(nearX, farX, i / (SurfaceProbes - 1f));
                var hit = Physics2D.Raycast(new Vector2(probeX, top), Vector2.down, top - bottom, ledgeMask);
                if (hit.collider != null)
                {
                    ledge = hit.collider;
                    surface = hit.point;
                    return;
                }
            }

            // The ray can miss on unusual shapes (a ledge thinner than the inset); fall back to the bounds.
            ledge = grabbed;
            surface = new Vector2(farX, grabbed.bounds.max.y);
        }

        private Vector2 RedBoxCenter()
        {
            var position = transform.position;
            return new Vector2(position.x + redXOffset * transform.localScale.x, position.y + redYOffset);
        }

        private Vector2 GreenBoxCenter()
        {
            var position = transform.position;
            return new Vector2(position.x + greenXOffset * transform.localScale.x, position.y + greenYOffset);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(RedBoxCenter(), new Vector2(redXSize, redYSize));
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(GreenBoxCenter(), new Vector2(greenXSize, greenYSize));
        }
    }
}
