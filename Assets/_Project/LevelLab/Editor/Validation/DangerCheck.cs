#if UNITY_EDITOR
using System.Linq;

namespace Scripts.LevelLab
{
    public class DangerCheck : ILevelLabCheck
    {
        public static int MinDangerForNonChill = 2;

        public void Run(RoomContext room, ValidationReport report)
        {
            report.Danger = room.Enemies.Count(e => !e.name.Contains("Fly")) + room.Placed.Count(t => t.name.StartsWith("Hole"));
            if (!report.Chill && report.Danger < MinDangerForNonChill)
                report.Warnings.Add($"only {report.Danger} danger enemy (non-chill rooms want {MinDangerForNonChill}+)");
        }
    }
}
#endif
