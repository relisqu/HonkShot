#if UNITY_EDITOR
using UnityEngine;

namespace Scripts.LevelLab
{
    public class OutlineCheck : ILevelLabCheck
    {
        public static float MinCornerAngle = 60f;
        public static float MinCorridorWidth = 2.5f;
        public static float MinSpawnWallDistance = 1f;

        public void Run(RoomContext room, ValidationReport report)
        {
            var outline = room.Outline;
            report.Area = Mathf.Abs(LevelLabGeometry.SignedArea(outline));
            if (report.Area < room.AreaRange.x || report.Area > room.AreaRange.y)
                report.Warnings.Add($"area {report.Area:0} outside floor-1 range [{room.AreaRange.x:0}, {room.AreaRange.y:0}]");

            int n = outline.Count;
            for (int i = 0; i < n; i++)
            {
                var corner = outline[i];
                float angle = LevelLabGeometry.CornerAngle(outline, i);
                if (LevelLabGeometry.IsConvex(outline, i, true) && angle < MinCornerAngle)
                    report.Errors.Add($"outline corner {i} at {corner:0.0} is {angle:0}° (acute wedge traps the ball)");

                for (int j = 0; j < n; j++)
                {
                    if (j == i || (j + 1) % n == i) continue;
                    float d = LevelLabGeometry.DistanceToSegment(corner, outline[j], outline[(j + 1) % n]);
                    if (d < MinCorridorWidth)
                        report.Errors.Add($"outline corner {i} at {corner:0.0} is {d:0.0}u from edge {j} (corridor too narrow)");
                }
            }

            if (!LevelLabGeometry.InsidePolygon(room.Spawn, outline)) report.Errors.Add("spawn point outside outline");
            else if (LevelLabGeometry.DistanceToOutline(room.Spawn, outline) < MinSpawnWallDistance)
                report.Warnings.Add($"spawn point closer than {MinSpawnWallDistance}u to a wall");
        }
    }
}
#endif
