#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.LevelLab
{
    public static class LevelLabGeometry
    {
        public static float SignedArea(List<Vector2> polygon)
        {
            float area = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Count];
                area += a.x * b.y - b.x * a.y;
            }

            return area * 0.5f;
        }

        public static bool InsidePolygon(Vector2 point, List<Vector2> polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                    inside = !inside;
            }

            return inside;
        }

        public static float DistanceToOutline(Vector2 point, List<Vector2> polygon)
        {
            float best = float.MaxValue;
            for (int i = 0; i < polygon.Count; i++)
                best = Mathf.Min(best, DistanceToSegment(point, polygon[i], polygon[(i + 1) % polygon.Count]));
            return best;
        }

        public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(point, a + ab * t);
        }

        public static float CornerAngle(List<Vector2> polygon, int index)
        {
            GetCornerEdges(polygon, index, out var toPrevious, out var toNext);
            return Vector2.Angle(toPrevious, toNext);
        }

        public static bool IsConvex(List<Vector2> polygon, int index, bool countStraight = false)
        {
            GetCornerEdges(polygon, index, out var toPrevious, out var toNext);
            float cross = toPrevious.x * toNext.y - toPrevious.y * toNext.x;
            if (countStraight && Mathf.Approximately(cross, 0f)) return true;
            return Mathf.Sign(cross) == -Mathf.Sign(SignedArea(polygon));
        }

        private static void GetCornerEdges(List<Vector2> polygon, int index, out Vector2 toPrevious, out Vector2 toNext)
        {
            int n = polygon.Count;
            toPrevious = polygon[(index - 1 + n) % n] - polygon[index];
            toNext = polygon[(index + 1) % n] - polygon[index];
        }
    }
}
#endif
