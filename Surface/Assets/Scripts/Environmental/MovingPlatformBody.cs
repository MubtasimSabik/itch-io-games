using UnityEngine;

namespace Environmental
{
    /// <summary>
    /// Sets up the Rigidbody2D a moving platform needs so the physics engine carries whatever stands on it:
    /// kinematic (script-driven, not pushed around) and interpolated (smooth between physics steps).
    /// Platforms must then move with Rigidbody2D.MovePosition in physics time, never by setting the transform.
    /// </summary>
    public static class MovingPlatformBody
    {
        public static Rigidbody2D Ensure(GameObject platform)
        {
            if (!platform.TryGetComponent(out Rigidbody2D body)) body = platform.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            return body;
        }
    }
}
