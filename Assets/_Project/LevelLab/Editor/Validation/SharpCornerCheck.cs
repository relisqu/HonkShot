#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class SharpCornerCheck : ILevelLabCheck
    {
        public static float SharpAngle = 110f;
        public static float Clearance = 3f;

        public void Run(RoomContext room, ValidationReport report)
        {
            var outline = room.Outline;
            for (int i = 0; i < outline.Count; i++)
            {
                float angle = LevelLabGeometry.CornerAngle(outline, i);
                if (angle >= SharpAngle || !LevelLabGeometry.IsConvex(outline, i)) continue;

                var corner = outline[i] + room.Offset;
                foreach (var (solid, colliders) in room.Solids)
                {
                    float d = colliders.Min(c => Vector2.Distance(c.ClosestPoint(corner), corner));
                    if (d < Clearance)
                        report.Warnings.Add($"{solid.name} at {room.Local(solid):0.0} is {d:0.0}u from the {angle:0} deg corner at {outline[i]:0.0}");
                }
            }
        }
    }
}
#endif
