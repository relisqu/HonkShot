#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Scripts.Enemies;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class TrapSweepCheck : ILevelLabCheck
    {
        public static float LaunchSpeed = 20f;
        public static float Spacing = 1.5f;
        public static float Inset = 0.6f;
        public static float[] Angles = { 6f, 18f, 35f };
        public static int RandomShots = 80;
        public static float TrapWindow = 0.8f;
        public static int TrapContacts = 6;
        public static float TrapRadius = 1.2f;
        public static float MergeDistance = 1.5f;
        public static int ErrorShots = 2;

        public void Run(RoomContext room, ValidationReport report)
        {
            var planner = room.CreatePlanner(true);
            var traps = new List<(Vector2 at, int count)>();
            foreach (var (origin, direction) in BorderShots(room.Outline).Concat(RandomInteriorShots(room.Outline, report.Room)))
            {
                var start = origin + room.Offset;
                if (Physics2D.OverlapCircleAll(start, planner.Radius).Any(c => !c.isTrigger && !c.GetComponentInParent<EnemyHealth>())) continue;

                report.SweepShots++;
                if (!FindTrap(planner.Simulate(start, direction * LaunchSpeed, true), out var at)) continue;

                at -= room.Offset;
                int index = traps.FindIndex(x => Vector2.Distance(x.at, at) < MergeDistance);
                if (index < 0) traps.Add((at, 1));
                else traps[index] = (traps[index].at, traps[index].count + 1);
            }

            foreach (var (at, count) in traps)
            {
                string message = $"ball rattles near {at:0.0} ({count}/{report.SweepShots} sweep shots)";
                if (count >= ErrorShots) report.Errors.Add(message);
                else report.Warnings.Add(message);
            }
        }

        private static IEnumerable<(Vector2 origin, Vector2 direction)> BorderShots(List<Vector2> outline)
        {
            float orientation = Mathf.Sign(LevelLabGeometry.SignedArea(outline));
            for (int i = 0; i < outline.Count; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Count];
                var tangent = (b - a).normalized;
                var inward = orientation > 0 ? new Vector2(-tangent.y, tangent.x) : new Vector2(tangent.y, -tangent.x);
                float length = Vector2.Distance(a, b);
                for (float s = Spacing * 0.5f; s < length; s += Spacing)
                {
                    var origin = a + tangent * s + inward * Inset;
                    foreach (float angle in Angles)
                    foreach (var along in new[] { tangent, -tangent })
                    {
                        float radians = angle * Mathf.Deg2Rad;
                        yield return (origin, (along * Mathf.Cos(radians) + inward * Mathf.Sin(radians)).normalized);
                    }
                }
            }
        }

        private static IEnumerable<(Vector2 origin, Vector2 direction)> RandomInteriorShots(List<Vector2> outline, string seed)
        {
            var random = new System.Random(seed.GetHashCode());
            var min = new Vector2(outline.Min(p => p.x), outline.Min(p => p.y));
            var max = new Vector2(outline.Max(p => p.x), outline.Max(p => p.y));
            for (int shots = 0, tries = 0; shots < RandomShots && tries < RandomShots * 20; tries++)
            {
                var p = new Vector2(Mathf.Lerp(min.x, max.x, (float)random.NextDouble()), Mathf.Lerp(min.y, max.y, (float)random.NextDouble()));
                if (!LevelLabGeometry.InsidePolygon(p, outline) || LevelLabGeometry.DistanceToOutline(p, outline) < Inset) continue;
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                shots++;
                yield return (p, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
        }

        private static bool FindTrap(LevelLabShotPlanner.Result result, out Vector2 at)
        {
            at = default;
            var path = result.Path;
            var times = result.PathTimes;
            for (int i = 1; i < path.Count - 1; i++)
            {
                int j = i;
                while (j + 1 < path.Count - 1 && times[j + 1] - times[i] <= TrapWindow) j++;
                if (j - i + 1 < TrapContacts) continue;

                var centre = Vector2.zero;
                for (int k = i; k <= j; k++) centre += path[k];
                centre /= j - i + 1;
                if (Enumerable.Range(i, j - i + 1).Any(k => Vector2.Distance(path[k], centre) > TrapRadius)) continue;

                at = centre;
                return true;
            }

            return false;
        }
    }
}
#endif
