using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Pure ballistic trajectory solver utilities for gravity-affected 2D projectiles.
    /// </summary>
    public static class BallisticUtility
    {
        private const float MinHorizontalDelta = 0.05f;
        private const float MinGravityEpsilon = 0.001f;
        private const float RangeSafetyMargin = 1.05f;

        /// <summary>
        /// Computes a low-arc launch velocity from <paramref name="origin"/> to land on <paramref name="target"/>
        /// under Unity's active Physics2D gravity scaled by <paramref name="gravityScale"/>.
        /// Automatically falls back to straight aiming for near-vertical shots or zero gravity, and applies a
        /// capped speed boost if the elevated target lies slightly beyond nominal range at <paramref name="speed"/>.
        /// </summary>
        /// <param name="origin">Projectile world spawn coordinate.</param>
        /// <param name="target">Target world coordinate (typically collider center).</param>
        /// <param name="speed">Preferred launch speed in world units per second.</param>
        /// <param name="gravityScale">Rigidbody2D gravity scale applied to the projectile.</param>
        /// <param name="maxSpeedMultiplier">Upper multiplier allowed when boosting speed for out-of-range targets.</param>
        /// <returns>Initial world-space velocity vector.</returns>
        public static Vector2 SolveLowArcVelocity(
            Vector2 origin,
            Vector2 target,
            float speed,
            float gravityScale,
            float maxSpeedMultiplier = 1.35f)
        {
            Vector2 delta = target - origin;
            if (delta.sqrMagnitude <= MinGravityEpsilon * MinGravityEpsilon)
            {
                return Vector2.right * speed;
            }

            float g = Mathf.Abs(Physics2D.gravity.y) * Mathf.Max(0f, gravityScale);
            float x = Mathf.Abs(delta.x);
            float y = delta.y;

            if (g <= MinGravityEpsilon || x <= MinHorizontalDelta)
            {
                return delta.normalized * speed;
            }

            float v = Mathf.Max(MinGravityEpsilon, speed);
            if (TrySolveLowArc(delta.x, x, y, v, g, out Vector2 velocity))
            {
                return velocity;
            }

            float minReachSpeed = Mathf.Sqrt(g * (y + Mathf.Sqrt(x * x + y * y)));
            float maxAllowedSpeed = v * Mathf.Max(1f, maxSpeedMultiplier);
            float effectiveSpeed = Mathf.Min(minReachSpeed * RangeSafetyMargin, maxAllowedSpeed);

            if (TrySolveLowArc(delta.x, x, y, effectiveSpeed, g, out Vector2 boostedVelocity))
            {
                return boostedVelocity;
            }

            float optTan = (effectiveSpeed * effectiveSpeed) / (g * x);
            float optTheta = Mathf.Atan(optTan);
            return BuildVelocity(delta.x, effectiveSpeed, optTheta);
        }

        private static bool TrySolveLowArc(
            float deltaX,
            float horizontalDist,
            float deltaY,
            float launchSpeed,
            float gravity,
            out Vector2 velocity)
        {
            float v2 = launchSpeed * launchSpeed;
            float v4 = v2 * v2;
            float discriminant = v4 - gravity * (gravity * horizontalDist * horizontalDist + 2f * deltaY * v2);

            if (discriminant < 0f)
            {
                velocity = Vector2.zero;
                return false;
            }

            float tanTheta = (v2 - Mathf.Sqrt(discriminant)) / (gravity * horizontalDist);
            float theta = Mathf.Atan(tanTheta);
            velocity = BuildVelocity(deltaX, launchSpeed, theta);
            return true;
        }

        private static Vector2 BuildVelocity(float deltaX, float speed, float theta)
        {
            float signX = deltaX >= 0f ? 1f : -1f;
            return new Vector2(signX * speed * Mathf.Cos(theta), speed * Mathf.Sin(theta));
        }
    }
}
