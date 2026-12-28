#if UNITY_EDITOR
using System.Collections.Generic;
using Scripts.LevelObjects.MoveRoads;
using Scripts.LevelSystem.LevelObjects.MoveRoads;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Scripts.LevelLab
{
    public static class LevelLabRoads
    {
        private static readonly HashSet<string> BakedSplines = new() { "MainSpline", "GrassSpline" };

        public static void ApplyPath(GameObject road, List<Vector2> path, string recipeId)
        {
            var movement = road.GetComponentInChildren<MoveRoadMovement>(true);
            var container = movement ? movement.SplineContainer : null;
            if (!container || path.Count < 2)
            {
                Debug.LogError($"[LevelLab] {recipeId}: '{road.name}' needs a MoveRoad spline and a path of 2+ points");
                return;
            }

            var points = new List<Vector3>();
            foreach (var p in path)
            {
                var local = container.transform.InverseTransformPoint(new Vector3(p.x, p.y, container.transform.position.z));
                points.Add(new Vector3(local.x, local.y, 0f));
            }

            var spline = container.Spline;
            spline.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                var forward = points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)];
                var rotation = Quaternion.LookRotation(forward.normalized, Vector3.back);
                spline.Add(new BezierKnot(points[i], float3.zero, float3.zero, rotation), TangentMode.AutoSmooth);
            }

            EditorUtility.SetDirty(container);
            var visual = road.GetComponentInChildren<MoveRoadSplineVisual>(true);
            if (visual) visual.UpdateSecondSpline();

            foreach (var instantiate in road.GetComponentsInChildren<SplineInstantiate>(true))
                if (BakedSplines.Contains(instantiate.name)) Bake(instantiate);
        }

        public static bool TryGetEnd(GameObject road, out Vector2 end, out Vector2 direction)
        {
            end = direction = Vector2.zero;
            var movement = road.GetComponentInChildren<MoveRoadMovement>(true);
            var container = movement ? movement.SplineContainer : null;
            if (!container || container.Spline.Count < 2) return false;

            container.Evaluate(1f, out float3 position, out float3 tangent, out _);
            end = new Vector2(position.x, position.y);
            direction = new Vector2(tangent.x, tangent.y).normalized;
            return direction.sqrMagnitude > 0.5f;
        }

        private static void Bake(SplineInstantiate instantiate)
        {
            instantiate.UpdateInstances();
            var parent = instantiate.transform;
            var instances = new List<Transform>();
            foreach (Transform child in parent)
            {
                if ((child.gameObject.hideFlags & HideFlags.DontSave) == 0) continue;
                foreach (Transform instance in child) instances.Add(instance);
            }

            for (int i = 0; i < instances.Count; i++)
            {
                var instance = instances[i];
                var source = PrefabUtility.GetCorrespondingObjectFromSource(instance.gameObject);
                var copy = source
                    ? (GameObject)PrefabUtility.InstantiatePrefab(source, parent)
                    : Object.Instantiate(instance.gameObject, parent);
                copy.hideFlags = HideFlags.None;
                copy.name = $"Instance-{i}";
                copy.transform.SetPositionAndRotation(instance.position, instance.rotation);
                copy.transform.localScale = Divide(instance.lossyScale, parent.lossyScale);
            }

            instantiate.Clear();
            Object.DestroyImmediate(instantiate);
        }

        private static Vector3 Divide(Vector3 a, Vector3 b) => new(a.x / b.x, a.y / b.y, a.z / b.z);
    }
}
#endif
