#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Scripts.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace Scripts.LevelLab
{
    public static class LevelLabRoomBuilder
    {
        public const string RecipesFolder = "Assets/_Project/LevelLab/Recipes";
        public const string OutputFolder = "Assets/_Project/Resources/Prefabs/Rooms/LevelLab_Floor1";
        private const string BaseRoomPath = "Assets/_Project/Resources/Prefabs/Rooms/Room.prefab";
        private const string RoadKey = "MoveRoad";
        private const float DoorOutwardOffset = 0.58f;
        private const float MinDoorEdgeLength = 2f;
        private const float MaxDoorEdgeSlope = 0.3f;

        private static readonly HashSet<string> WalkableKeys = new() { "PointObject", "Arrow", RoadKey };

        [MenuItem("Tools/LevelLab/Build All Recipes")]
        public static void BuildAllMenu()
        {
            var built = BuildAll();
            Debug.Log($"[LevelLab] Built {built.Count} rooms into {OutputFolder}");
        }

        public static List<string> BuildAll()
        {
            var result = new List<string>();
            foreach (var file in Directory.GetFiles(RecipesFolder, "*.json"))
            {
                if (Path.GetFileName(file).StartsWith("_")) continue;
                var path = BuildFile(file);
                if (path != null) result.Add(path);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        public static string BuildFile(string jsonPath)
        {
            try
            {
                return Build(JsonUtility.FromJson<RoomRecipe>(File.ReadAllText(jsonPath)));
            }
            catch (System.ArgumentException e)
            {
                Debug.LogError($"[LevelLab] Can't parse {jsonPath}: {e.Message}");
                return null;
            }
        }

        public static string Build(RoomRecipe recipe)
        {
            var outline = recipe.OutlinePoints();
            if (outline.Count < 3)
            {
                Debug.LogError($"[LevelLab] {recipe.id}: outline needs at least 3 points");
                return null;
            }

            if (LevelLabGeometry.SignedArea(outline) > 0) outline.Reverse();
            if (!AssetDatabase.IsValidFolder(OutputFolder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(OutputFolder).Replace('\\', '/'), Path.GetFileName(OutputFolder));

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BaseRoomPath));
            string savePath = $"{OutputFolder}/{recipe.FileName}.prefab";
            try
            {
                instance.name = recipe.FileName;
                instance.transform.position = Vector3.zero;
                var root = instance.transform;

                var field = root.Find("Field");
                SetOutline(field.GetComponent<SpriteShapeController>(), outline, field.localPosition);
                ClearChildren(root.Find("grassDecorations"), null);
                var levelObjects = root.Find("LevelObjects");
                ClearChildren(levelObjects, "Walls");

                var spawn = RoomRecipe.ToVector(recipe.spawn, Vector2.zero);
                root.Find("SpawnPoint").localPosition = spawn;
                root.Find("ExitPoint").localPosition = RoomRecipe.ToVector(recipe.exit, spawn);

                var door = root.Find("Door");
                var doorPosition = RoomRecipe.ToVector(recipe.door, DefaultDoorPosition(outline));
                door.localPosition = new Vector3(doorPosition.x, doorPosition.y, door.localPosition.z);

                SpawnObjects(recipe, levelObjects, outline, spawn);

                PrefabUtility.SaveAsPrefabAsset(instance, savePath, out bool saved);
                if (!saved)
                {
                    Debug.LogError($"[LevelLab] {recipe.id}: failed to save {savePath}");
                    return null;
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }

            RefreshWalls(savePath);
            return savePath;
        }

        private static void SpawnObjects(RoomRecipe recipe, Transform levelObjects, List<Vector2> outline, Vector2 spawn)
        {
            if (recipe.objects == null) return;

            var walkers = new List<(RecipeObject recipe, GameObject spawned)>();
            var walkerContext = new LevelLabWalkerPaths.Context { Outline = outline, Spawn = spawn };
            foreach (var obj in recipe.objects)
            {
                var spawned = SpawnObject(obj, levelObjects, recipe.id);
                if (!spawned) continue;

                if (LevelLabWalkerPaths.IsWalkerKey(obj.key)) walkers.Add((obj, spawned));
                else if (obj.key == RoadKey) LevelLabRoads.ApplyPath(spawned, obj.PathPoints(), recipe.id);

                if (!WalkableKeys.Contains(obj.key) && !spawned.GetComponentInChildren<EnemyHealth>(true))
                    walkerContext.Obstacles.AddRange(spawned.GetComponentsInChildren<Collider2D>(true).Where(c => c.enabled));
            }

            Physics2D.SyncTransforms();
            foreach (var (obj, spawned) in walkers)
            {
                var route = LevelLabWalkerPaths.ChoosePath(obj, walkerContext, out bool closed);
                LevelLabWalkerPaths.Apply(spawned, route, closed, recipe.id);
            }
        }

        private static GameObject SpawnObject(RecipeObject obj, Transform levelObjects, string recipeId)
        {
            if (!LevelLabCatalog.TryGetPrefabPath(obj.key, out var prefabPath))
            {
                Debug.LogError($"[LevelLab] {recipeId}: unknown object key '{obj.key}'");
                return null;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab)
            {
                Debug.LogError($"[LevelLab] {recipeId}: prefab missing at {prefabPath}");
                return null;
            }

            var spawned = (GameObject)PrefabUtility.InstantiatePrefab(prefab, levelObjects);
            var path = obj.PathPoints();
            var anchor = path.Count > 0 ? path[0] : obj.Position;
            var prefabScale = prefab.transform.localScale;
            spawned.transform.position = new Vector3(anchor.x, anchor.y, prefab.transform.localPosition.z);
            spawned.transform.localRotation = Quaternion.Euler(0, 0, obj.rot);
            spawned.transform.localScale = new Vector3(prefabScale.x * obj.Scale.x, prefabScale.y * obj.Scale.y, prefabScale.z);
            return spawned;
        }

        private static void SetOutline(SpriteShapeController controller, List<Vector2> outline, Vector3 fieldLocalPosition)
        {
            var spline = controller.spline;
            spline.Clear();
            for (int i = 0; i < outline.Count; i++)
            {
                var p = outline[i];
                spline.InsertPointAt(i, new Vector3(p.x - fieldLocalPosition.x, p.y - fieldLocalPosition.y, 0));
                spline.SetTangentMode(i, ShapeTangentMode.Linear);
            }

            spline.isOpenEnded = false;
            controller.RefreshSpriteShape();
        }

        private static Vector2 DefaultDoorPosition(List<Vector2> outline)
        {
            float bestY = float.MinValue;
            var best = Vector2.zero;
            for (int i = 0; i < outline.Count; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Count];
                var edge = b - a;
                if (edge.magnitude < MinDoorEdgeLength || Mathf.Abs(edge.normalized.y) > MaxDoorEdgeSlope) continue;
                var middle = (a + b) * 0.5f;
                if (middle.y <= bestY) continue;
                bestY = middle.y;
                best = middle;
            }

            return best + Vector2.up * DoorOutwardOffset;
        }

        private static void ClearChildren(Transform parent, string keepName)
        {
            if (!parent) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (child.name != keepName) Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void RefreshWalls(string prefabPath)
        {
            var result = RoomPrefabRefresher.RefreshRoomPrefab(prefabPath, out _);
            if (result != RoomPrefabRefresher.Result.Refreshed)
                Debug.LogWarning($"[LevelLab] Wall refresh for {prefabPath}: {result}");
        }
    }
}
#endif
