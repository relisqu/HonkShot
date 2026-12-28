#if UNITY_EDITOR
using System.Collections.Generic;
using Scripts.Enemies;
using UnityEditor;
using UnityEngine;

namespace Scripts.LevelLab
{
    public static class LevelLabWalkerPaths
    {
        public static float Clearance = 0.9f;
        public static float SpawnClearance = 4.2f;
        public static float LineHalfLength = 2f;
        public static float SampleStep = 0.25f;
        public static readonly float[] Scales = { 1f, 0.75f, 0.55f };
        public static readonly Vector2[] TriangleShape = { new(0f, 0f), new(1.6f, 2.05f), new(4.14f, 0.22f) };

        public class Context
        {
            public List<Vector2> Outline;
            public Vector2 Spawn;
            public List<Collider2D> Obstacles = new();
        }

        public static bool IsWalkerKey(string key) => key == "Walker" || key == "WalkerSpot";

        public static List<Vector2> ChoosePath(RecipeObject recipeObject, Context context, out bool closed)
        {
            var explicitPath = recipeObject.PathPoints();
            if (explicitPath.Count >= 2)
            {
                closed = explicitPath.Count >= 3;
                return explicitPath;
            }

            bool triangle = recipeObject.key == "WalkerSpot";
            closed = triangle;
            List<Vector2> best = null;
            float bestScore = float.MinValue;
            foreach (float scale in Scales)
            {
                for (int step = 0; step < 12; step++)
                {
                    var candidate = triangle
                        ? Triangle(recipeObject.Position, step * 30f, scale)
                        : Line(recipeObject.Position, step * 15f, scale);
                    float score = Score(candidate, closed, context) + scale * 0.3f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = candidate;
                }

                if (bestScore >= Clearance) break;
            }

            return StartFarthestFromSpawn(best, closed, context.Spawn);
        }

        public static void Apply(GameObject walkerSpot, List<Vector2> path, bool closed, string recipeId)
        {
            var walker = walkerSpot.GetComponentInChildren<WalkingEnemy>(true);
            var spots = walkerSpot.transform.Find("Spots");
            if (!walker || !spots || path == null || path.Count < 2)
            {
                Debug.LogError($"[LevelLab] {recipeId}: can't set a walker path on '{walkerSpot.name}'");
                return;
            }

            float z = walkerSpot.transform.position.z;
            walkerSpot.transform.position = new Vector3(path[0].x, path[0].y, z);
            spots.localPosition = Vector3.zero;
            walker.transform.localPosition = Vector3.zero;

            while (spots.childCount < path.Count)
                new GameObject($"Spot ({spots.childCount})").transform.SetParent(spots, false);

            var serialized = new SerializedObject(walker);
            var points = serialized.FindProperty("_pathPoints");
            points.arraySize = path.Count;
            for (int i = 0; i < spots.childCount; i++)
            {
                var spot = spots.GetChild(i);
                var p = i < path.Count ? path[i] : path[0];
                spot.position = new Vector3(p.x, p.y, z);
                if (i < path.Count) points.GetArrayElementAtIndex(i).objectReferenceValue = spot;
            }

            serialized.FindProperty("_walkingType").enumValueIndex = (int)(closed ? WalkingType.Closed : WalkingType.YoYo);
            serialized.FindProperty("_currentTargetIndex").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static float Score(List<Vector2> path, bool closed, Context context)
        {
            float min = float.MaxValue;
            int segments = closed ? path.Count : path.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                var a = path[i];
                var b = path[(i + 1) % path.Count];
                int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / SampleStep));
                for (int s = 0; s <= samples; s++)
                {
                    var p = Vector2.Lerp(a, b, s / (float)samples);
                    if (!LevelLabGeometry.InsidePolygon(p, context.Outline)) return -1f;
                    if (Vector2.Distance(p, context.Spawn) < SpawnClearance) return -0.5f;
                    min = Mathf.Min(min, LevelLabGeometry.DistanceToOutline(p, context.Outline));
                    foreach (var obstacle in context.Obstacles)
                        min = Mathf.Min(min, Vector2.Distance(p, obstacle.ClosestPoint(p)));
                }
            }

            return min;
        }

        private static List<Vector2> StartFarthestFromSpawn(List<Vector2> path, bool closed, Vector2 spawn)
        {
            if (path == null) return null;
            int far = 0;
            for (int i = 1; i < path.Count; i++)
                if (Vector2.Distance(path[i], spawn) > Vector2.Distance(path[far], spawn)) far = i;
            if (far == 0) return path;
            if (!closed)
            {
                path.Reverse();
                return path;
            }

            var rotated = new List<Vector2>();
            for (int i = 0; i < path.Count; i++) rotated.Add(path[(far + i) % path.Count]);
            return rotated;
        }

        private static List<Vector2> Line(Vector2 centre, float angle, float scale)
        {
            var half = (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right) * LineHalfLength * scale;
            return new List<Vector2> { centre - half, centre + half };
        }

        private static List<Vector2> Triangle(Vector2 centre, float angle, float scale)
        {
            var centroid = (TriangleShape[0] + TriangleShape[1] + TriangleShape[2]) / 3f;
            var rotation = Quaternion.Euler(0, 0, angle);
            var points = new List<Vector2>();
            foreach (var p in TriangleShape)
                points.Add(centre + (Vector2)(rotation * (Vector3)((p - centroid) * scale)));
            return points;
        }
    }
}
#endif
