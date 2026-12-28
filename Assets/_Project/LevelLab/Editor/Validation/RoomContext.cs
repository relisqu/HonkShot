#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Scripts.Player;
using UnityEngine;

namespace Scripts.LevelLab
{
    public interface ILevelLabCheck
    {
        void Run(RoomContext room, ValidationReport report);
    }

    public class ValidationReport
    {
        public string Room;
        public float Area;
        public int Enemies;
        public int Danger;
        public int Sliders;
        public int Cannons;
        public int Points;
        public int SweepShots;
        public readonly List<string> Errors = new();
        public readonly List<string> Warnings = new();

        public bool Chill => Danger == 0;
        public bool Passed => Errors.Count == 0;
    }

    public class RoomContext
    {
        public Vector2 Offset;
        public Vector2 AreaRange;
        public List<Vector2> Outline;
        public Vector2 Spawn;
        public List<Collider2D> Walls;
        public List<Transform> Placed;
        public List<Transform> Enemies;
        public List<(Transform Object, List<Collider2D> Colliders)> Solids;

        public Vector2 Local(Transform t) => (Vector2)t.position - Offset;

        public static List<Collider2D> SolidColliders(Transform t) =>
            t.GetComponentsInChildren<Collider2D>(true).Where(c => !c.isTrigger && c.enabled).ToList();

        public static float MinDistance(List<Collider2D> a, List<Collider2D> b)
        {
            float best = float.MaxValue;
            foreach (var ca in a)
            foreach (var cb in b)
            {
                var distance = Physics2D.Distance(ca, cb);
                if (distance.isValid && distance.distance < best) best = distance.distance;
            }

            return best;
        }

        public LevelLabShotPlanner CreatePlanner(bool ignoreEnemies)
        {
            var player = Object.FindObjectOfType<PlayerBouncingObject>(true);
            var ball = player ? player.Collider : null;
            var body = ball ? ball.GetComponentInParent<Rigidbody2D>() : null;
            int layer = ball ? ball.gameObject.layer : LayerMask.NameToLayer("Player");
            return new LevelLabShotPlanner(null, Mathf.Max(0, layer))
            {
                Damping = body ? body.linearDamping : 0f,
                IgnoreEnemies = ignoreEnemies
            };
        }
    }
}
#endif
