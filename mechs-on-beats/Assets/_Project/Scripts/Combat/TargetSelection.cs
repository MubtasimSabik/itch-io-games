using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// Free-flow target choice, kept pure for testing: nearest candidate on the side the player is
    /// pushing toward (or facing), within horizontal range and a vertical band.
    /// </summary>
    public static class TargetSelection
    {
        /// <returns>Index into <paramref name="candidates"/>, or -1 if none qualify.</returns>
        public static int PickIndex(Vector2 origin, int direction, Vector2[] candidates, int count, float range, float maxVertical)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float dx = candidates[i].x - origin.x;
                float dy = candidates[i].y - origin.y;
                if (dx * direction <= 0f) continue;              // behind us
                if (Mathf.Abs(dx) > range) continue;
                if (Mathf.Abs(dy) > maxVertical) continue;
                float d = Mathf.Abs(dx);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
