#if UNITY_EDITOR
using Scripts.LevelSystem.LevelObjects;
using UnityEngine;

namespace Scripts.LevelLab
{
    public class SolidSpacingCheck : ILevelLabCheck
    {
        public static float SealedGap = 0.75f;
        public static float MinFreeGap = 2.1f;
        public static float MinBounciness = 0.85f;
        public static float TiltTolerance = 3f;
        public static float OverlapTolerance = 0.05f;

        public void Run(RoomContext room, ValidationReport report)
        {
            var solids = room.Solids;
            foreach (var (solid, _) in solids)
            foreach (var bounce in solid.GetComponentsInChildren<BounceObject>(true))
                if (bounce.Bounciness < MinBounciness)
                    report.Errors.Add($"{solid.name} has bounciness {bounce.Bounciness:0.00} (speed killer)");

            for (int i = 0; i < solids.Count; i++)
            {
                var (solid, colliders) = solids[i];
                float wallGap = RoomContext.MinDistance(colliders, room.Walls);
                if (wallGap > SealedGap && wallGap < MinFreeGap)
                    report.Errors.Add($"{solid.name} at {room.Local(solid):0.0} leaves a {wallGap:0.00}u gap to a wall (ball trap risk)");
                else if (wallGap < MinFreeGap && IsTilted(solid))
                    report.Errors.Add($"{solid.name} at {room.Local(solid):0.0} is tilted and {wallGap:0.00}u from a wall (V-wedge)");

                for (int j = i + 1; j < solids.Count; j++)
                {
                    float gap = RoomContext.MinDistance(colliders, solids[j].Colliders);
                    if (gap < -OverlapTolerance) report.Warnings.Add($"{solid.name} overlaps {solids[j].Object.name}");
                    else if (gap > SealedGap && gap < MinFreeGap)
                        report.Warnings.Add($"{solid.name} and {solids[j].Object.name} leave a {gap:0.00}u gap");
                }
            }
        }

        private static bool IsTilted(Transform solid)
        {
            foreach (var box in solid.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box.isTrigger) continue;
                float z = Mathf.Repeat(box.transform.eulerAngles.z, 90f);
                if (z > TiltTolerance && z < 90f - TiltTolerance) return true;
            }

            return false;
        }
    }
}
#endif
