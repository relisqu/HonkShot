#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Scripts.Enemies;
using Scripts.LevelSystem.LevelGeneration;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace Scripts.LevelLab
{
    public static class LevelLabValidator
    {
        public const string ReportsFolder = "Assets/_Project/LevelLab/Reports";
        private const string Floor1ConfigPath = "Assets/_Project/Resources/Data/Floors/FloorConfig_01.asset";
        private static readonly Vector3 TestOffset = new(0, 1000, 0);

        public static float AreaTolerance = 0.2f;

        private static readonly ILevelLabCheck[] Checks =
        {
            new OutlineCheck(),
            new PlacementCheck(),
            new SolidSpacingCheck(),
            new SharpCornerCheck(),
            new DangerCheck(),
            new PurposeCheck(),
            new WalkerRouteCheck(),
            new TrapSweepCheck(),
        };

        [MenuItem("Tools/LevelLab/Validate LevelLab Rooms")]
        public static void ValidateLevelLabMenu()
        {
            WriteReport(ValidatePaths(LevelLabPlaytestMenu.LevelLabRoomPaths()), "validation_levellab.txt");
        }

        [MenuItem("Tools/LevelLab/Validate Floor 1 Rooms")]
        public static void ValidateFloor1Menu()
        {
            WriteReport(ValidatePaths(Floor1RoomPaths()), "validation_floor1.txt");
        }

        public static List<string> Floor1RoomPaths()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(Floor1ConfigPath);
            return config.RoomModels.Where(m => m != null && m.RoomPrefab)
                .Select(m => AssetDatabase.GetAssetPath(m.RoomPrefab)).Distinct().ToList();
        }

        public static List<ValidationReport> ValidatePaths(List<string> paths)
        {
            var floor1Areas = Floor1RoomPaths()
                .Select(p => Mathf.Abs(LevelLabGeometry.SignedArea(WorldOutline(AssetDatabase.LoadAssetAtPath<GameObject>(p)))))
                .ToList();
            var areaRange = new Vector2(floor1Areas.Min() * (1 - AreaTolerance), floor1Areas.Max() * (1 + AreaTolerance));
            return paths.Select(p => Validate(AssetDatabase.LoadAssetAtPath<GameObject>(p), areaRange)).ToList();
        }

        public static ValidationReport Validate(GameObject roomPrefab, Vector2 areaRange)
        {
            var report = new ValidationReport { Room = roomPrefab.name };
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab);
            try
            {
                instance.transform.position = TestOffset;
                Physics2D.SyncTransforms();
                var context = CreateContext(instance, areaRange);
                foreach (var check in Checks) check.Run(context, report);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }

            return report;
        }

        public static List<Vector2> WorldOutline(GameObject room)
        {
            var field = room.transform.Find("Field");
            var spline = field.GetComponent<SpriteShapeController>().spline;
            var points = new List<Vector2>();
            for (int i = 0; i < spline.GetPointCount(); i++)
                points.Add(field.TransformPoint(spline.GetPosition(i)));
            return points;
        }

        private static RoomContext CreateContext(GameObject room, Vector2 areaRange)
        {
            var offset = (Vector2)TestOffset;
            var levelObjects = room.transform.Find("LevelObjects");
            var placed = levelObjects.Cast<Transform>().Where(t => t.name != "Walls").ToList();
            return new RoomContext
            {
                Offset = offset,
                AreaRange = areaRange,
                Outline = WorldOutline(room).Select(p => p - offset).ToList(),
                Spawn = (Vector2)room.GetComponent<Room>().SpawnPointTransform.position - offset,
                Walls = RoomContext.SolidColliders(levelObjects.Find("Walls")),
                Placed = placed,
                Enemies = placed.Where(t => t.GetComponentInChildren<EnemyHealth>(true)).ToList(),
                Solids = placed.Where(t => !t.GetComponentInChildren<EnemyHealth>(true))
                    .Select(t => (t, RoomContext.SolidColliders(t)))
                    .Where(x => x.Item2.Count > 0)
                    .ToList(),
            };
        }

        private static void WriteReport(List<ValidationReport> reports, string fileName)
        {
            var sb = new StringBuilder();
            foreach (var r in reports)
            {
                sb.AppendLine($"{(r.Passed ? "PASS" : "FAIL")} {r.Room} area={r.Area:0} enemies={r.Enemies} danger={r.Danger}" +
                              $"{(r.Chill ? " CHILL" : "")} sliders={r.Sliders} cannons={r.Cannons} points={r.Points} sweep={r.SweepShots}");
                foreach (var e in r.Errors) sb.AppendLine("   ERROR " + e);
                foreach (var w in r.Warnings) sb.AppendLine("   warn  " + w);
            }

            Directory.CreateDirectory(ReportsFolder);
            File.WriteAllText(Path.Combine(ReportsFolder, fileName), sb.ToString());
            Debug.Log($"[LevelLab] Validation: {reports.Count(r => r.Passed)}/{reports.Count} passed -> {ReportsFolder}/{fileName}\n{sb}");
        }
    }
}
#endif
