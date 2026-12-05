using UnityEngine;

namespace FruitSlash.Core
{
    /// <summary>
    /// Pure zero-allocation geometric and physics utilities for continuous swipe collision,
    /// trail interpolation, slice angle alignment, and predictable arc trajectories.
    /// </summary>
    public static class MathUtils
    {
        /// <summary>
        /// Analytic continuous line-segment vs circle intersection test.
        /// Guarantees fast swipes never tunnel past fruits between frames.
        /// </summary>
        public static bool SegmentIntersectsCircle(Vector2 segA, Vector2 segB, Vector2 center, float radius)
        {
            if (radius < 0f) return false;
            float distSq = PointToSegmentDistanceSq(center, segA, segB);
            return distSq <= radius * radius;
        }

        public static float PointToSegmentDistanceSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float abLenSq = ab.sqrMagnitude;
            if (abLenSq <= 1e-8f)
            {
                return (p - a).sqrMagnitude;
            }

            float t = Vector2.Dot(p - a, ab) / abLenSq;
            t = Mathf.Clamp01(t);
            Vector2 closest = a + ab * t;
            return (p - closest).sqrMagnitude;
        }

        /// <summary>
        /// Smooth Catmull-Rom spline interpolation for silky swipe trails.
        /// </summary>
        public static Vector2 CatmullRomPoint(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        /// <summary>
        /// Computes the Z-rotation in degrees so that a vertical cut seam (up axis) aligns with sliceDir.
        /// </summary>
        public static float CalculateCutAngleDegrees(Vector2 sliceDirection)
        {
            if (sliceDirection.sqrMagnitude < 1e-6f)
            {
                return 0f;
            }
            float angleFromRight = Mathf.Atan2(sliceDirection.y, sliceDirection.x) * Mathf.Rad2Deg;
            // Our sliced fruit half sprites have their cut seam vertical (along +Y, 90 degrees).
            return angleFromRight - 90f;
        }

        /// <summary>
        /// Computes predictable vertical launch velocity to reach a target apex height under gravity.
        /// </summary>
        public static Vector2 ComputeLaunchVelocity(
            Vector2 spawnPos,
            float targetApexX,
            float targetApexY,
            float gravityMagnitude)
        {
            float g = Mathf.Max(0.1f, Mathf.Abs(gravityMagnitude));
            float deltaY = Mathf.Max(0.5f, targetApexY - spawnPos.y);
            float vy = Mathf.Sqrt(2f * g * deltaY);
            float timeToApex = vy / g;
            float vx = (targetApexX - spawnPos.x) / Mathf.Max(0.25f, timeToApex);
            return new Vector2(vx, vy);
        }

        public static float ComputeAccuracy(int sliced, int missed)
        {
            int total = sliced + missed;
            if (total <= 0) return 100f;
            return Mathf.Clamp(100f * sliced / total, 0f, 100f);
        }
    }
}
