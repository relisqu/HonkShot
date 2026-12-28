#if UNITY_EDITOR
using System.Linq;
using Scripts.Enemies;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class PlacementCheck : ILevelLabCheck
    {
        public static float MinEnemySpawnDistance = 4f;
        public static float EntrySightRange = 6f;

        public void Run(RoomContext room, ValidationReport report)
        {
            report.Enemies = room.Enemies.Count;
            if (room.Enemies.Count == 0) report.Errors.Add("no enemies");

            foreach (var t in room.Placed)
            {
                var position = room.Local(t);
                if (!LevelLabGeometry.InsidePolygon(position, room.Outline))
                    report.Errors.Add($"{t.name} at {position:0.0} is outside the outline");
            }

            foreach (var enemy in room.Enemies)
            {
                var position = room.Local(enemy);
                float distance = Vector2.Distance(position, room.Spawn);
                if (distance < MinEnemySpawnDistance) report.Errors.Add($"{enemy.name} only {distance:0.0}u from spawn");
                if (IsRanged(enemy) && distance < EntrySightRange && !SightBlocked(room, position, enemy))
                    report.Warnings.Add($"{enemy.name} has open sight on the spawn from {distance:0.0}u");

                var colliders = RoomContext.SolidColliders(enemy);
                if (colliders.Count == 0) continue;
                if (RoomContext.MinDistance(colliders, room.Walls) < 0f) report.Errors.Add($"{enemy.name} overlaps a wall");
                foreach (var (solid, solidColliders) in room.Solids)
                    if (RoomContext.MinDistance(colliders, solidColliders) < 0f) report.Errors.Add($"{enemy.name} overlaps {solid.name}");
            }
        }

        private static bool IsRanged(Transform enemy) =>
            enemy.name.Contains("Shoot") || enemy.name.Contains("Laser") || enemy.name.Contains("Spread");

        private static bool SightBlocked(RoomContext room, Vector2 enemyPosition, Transform enemy)
        {
            var blockers = room.Walls.Concat(room.Placed
                    .Where(t => t != enemy && !t.GetComponentInChildren<EnemyHealth>(true))
                    .SelectMany(RoomContext.SolidColliders))
                .ToHashSet();
            var hits = Physics2D.LinecastAll(room.Spawn + room.Offset, enemyPosition + room.Offset);
            return hits.Any(h => blockers.Contains(h.collider));
        }
    }
}
#endif
