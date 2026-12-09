using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The square play area, centred on the world origin. Bounds are enforced in code (clamping),
    /// not with wall colliders, so 350 enemies never pay for wall contacts.
    /// </summary>
    public static class Arena
    {
        public const float Size = 40f;
        public const float HalfSize = Size / 2f;

        /// <summary>Clamps a point so a body of the given radius stays fully inside the arena.</summary>
        public static Vector2 Clamp(Vector2 point, float radius = 0f)
        {
            float limit = HalfSize - radius;
            return new Vector2(
                Mathf.Clamp(point.x, -limit, limit),
                Mathf.Clamp(point.y, -limit, limit));
        }
    }
}
