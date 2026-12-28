#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class PurposeCheck : ILevelLabCheck
    {
        public static float LaunchSpeed = 20f;
        public static int MaxContacts = 3;
        public static float PickupHitDistance = 0.9f;
        public static float CannonSweep = 30f;
        public static int CannonAimsNeeded = 2;
        public static float RoadExitOffset = 0.3f;
        public static float CannonExitOffset = 0.6f;

        public void Run(RoomContext room, ValidationReport report)
        {
            var planner = room.CreatePlanner(false);
            planner.MaxContacts = MaxContacts;
            planner.Targets.AddRange(room.Placed.Where(t => t.name.StartsWith("PointObject") || t.name.StartsWith("Arrow")));
            report.Points = planner.Targets.Count;
            if (report.Points == 0) report.Warnings.Add("no PointObject/Arrow power pickups");

            foreach (var t in room.Placed)
            {
                if (t.name.StartsWith("MoveRoad")) CheckRoad(room, report, planner, t);
                else if (t.name.StartsWith("Cannon")) CheckCannon(room, report, planner, t);
            }
        }

        private static void CheckRoad(RoomContext room, ValidationReport report, LevelLabShotPlanner planner, Transform road)
        {
            report.Sliders++;
            if (!LevelLabRoads.TryGetEnd(road.gameObject, out var end, out var direction))
            {
                report.Errors.Add($"{road.name}: slider has no usable path");
                return;
            }

            if (!LeadsSomewhere(planner, end + direction * RoadExitOffset, direction))
                report.Errors.Add($"{road.name}: slider exit at {end - room.Offset:0.0} leads to no enemy or power pickup");
        }

        private static void CheckCannon(RoomContext room, ValidationReport report, LevelLabShotPlanner planner, Transform cannon)
        {
            report.Cannons++;
            int good = 0;
            foreach (float sweep in new[] { -CannonSweep, 0f, CannonSweep })
            {
                var direction = (Vector2)(Quaternion.Euler(0, 0, cannon.eulerAngles.z + sweep) * Vector3.up);
                if (LeadsSomewhere(planner, (Vector2)cannon.position + direction * CannonExitOffset, direction)) good++;
            }

            if (good < CannonAimsNeeded)
                report.Errors.Add($"{cannon.name} at {room.Local(cannon):0.0}: only {good}/3 aim directions lead to an enemy or power pickup");
        }

        private static bool LeadsSomewhere(LevelLabShotPlanner planner, Vector2 origin, Vector2 direction)
        {
            var result = planner.Simulate(origin, direction * LaunchSpeed);
            return result.EnemiesHit > 0 || result.MinTargetDistance < PickupHitDistance;
        }
    }
}
#endif
