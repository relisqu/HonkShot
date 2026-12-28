#if UNITY_EDITOR
using System.Collections.Generic;
using Scripts.Enemies;
using UnityEditor;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class WalkerRouteCheck : ILevelLabCheck
    {
        public static float WalkerRadius = 0.45f;
        public static float SpawnClearance = 3f;

        public void Run(RoomContext room, ValidationReport report)
        {
            foreach (var t in room.Placed)
            foreach (var walker in t.GetComponentsInChildren<WalkingEnemy>(true))
                CheckRoute(room, report, t, walker);
        }

        private static void CheckRoute(RoomContext room, ValidationReport report, Transform owner, WalkingEnemy walker)
        {
            var serialized = new SerializedObject(walker);
            var points = serialized.FindProperty("_pathPoints");
            var route = new List<Vector2>();
            for (int i = 0; i < points.arraySize; i++)
                if (points.GetArrayElementAtIndex(i).objectReferenceValue is Transform p) route.Add((Vector2)p.position - room.Offset);

            if (route.Count < 2)
            {
                report.Errors.Add($"{owner.name} at {room.Local(owner):0.0} has no patrol route (stands still)");
                return;
            }

            bool closed = serialized.FindProperty("_walkingType").enumValueIndex == (int)WalkingType.Closed;
            int segments = closed ? route.Count : route.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                var a = route[i];
                var b = route[(i + 1) % route.Count];
                if (!LevelLabGeometry.InsidePolygon(a, room.Outline)) report.Errors.Add($"{owner.name} route point {a:0.0} is outside the room");

                float spawnDistance = LevelLabGeometry.DistanceToSegment(room.Spawn, a, b);
                if (spawnDistance < SpawnClearance) report.Warnings.Add($"{owner.name} route passes {spawnDistance:0.0}u from spawn");

                var blocker = FirstBlocker(room, owner, a, b);
                if (blocker) report.Errors.Add($"{owner.name} route {a:0.0}->{b:0.0} runs into {(blocker.transform.parent ? blocker.transform.parent.name : blocker.name)}");
            }
        }

        private static Collider2D FirstBlocker(RoomContext room, Transform owner, Vector2 a, Vector2 b)
        {
            var direction = b - a;
            foreach (var hit in Physics2D.CircleCastAll(a + room.Offset, WalkerRadius, direction.normalized, direction.magnitude))
            {
                if (hit.collider.isTrigger || hit.collider.GetComponentInParent<EnemyHealth>()) continue;
                if (hit.collider.transform.IsChildOf(owner)) continue;
                return hit.collider;
            }

            return null;
        }
    }
}
#endif
