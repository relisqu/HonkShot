using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.U2D;

namespace Scripts.LevelSystem.TechnicalScripts
{
    [ExecuteAlways]
    public class CornerGenerator : MonoBehaviour
    {
        [System.Serializable]
        public class CornerVariant
        {
            public Sprite sprite;
            [Range(-1f, 1f)] public float targetDotDown = 1f;
        }

        private const string ChildTag = "_cornerDecor";
        private const float MinLength = 1e-6f;
        private const float DescendingEpsilon = 0.05f;

        [FormerlySerializedAs("spriteShape")] [SerializeField] private SpriteShapeController _spriteShape;
        [FormerlySerializedAs("cornerVariants")] [SerializeField] private List<CornerVariant> _cornerVariants = new();
        [FormerlySerializedAs("spawnParent")] [SerializeField] private Transform _spawnParent;

        [Header("Placement")]
        [FormerlySerializedAs("bottomDotThreshold")] [Range(-1f, 1f)] [SerializeField] private float _bottomDotThreshold = 0.5f;
        [Range(0f, 1f)] [SerializeField] private float _maxSlantBelow = 0.26f;
        [FormerlySerializedAs("pushOut")] [SerializeField] private float _pushOut = 0.05f;
        [FormerlySerializedAs("extraOffset")] [SerializeField] private Vector2 _extraOffset;
        [FormerlySerializedAs("sideDeflectByAngle")] [SerializeField, Min(0f)] private float _sideDeflect = 0.06f;
        [FormerlySerializedAs("mirrorOnLeft")] [SerializeField] private bool _mirrorOnLeft = true;
        [FormerlySerializedAs("baseScale")] [SerializeField] private Vector3 _baseScale = Vector3.one;

        [Header("Rendering")]
        [FormerlySerializedAs("sortingLayerName")] [SerializeField] private string _sortingLayerName = "Default";
        [FormerlySerializedAs("sortingOrder")] [SerializeField] private int _sortingOrder;
        [FormerlySerializedAs("autoRegenOnAwake")] [SerializeField] private bool _generateOnAwake = true;

        private void Awake()
        {
            if (_generateOnAwake) Generate();
        }

        private void OnValidate()
        {
            if (!_spriteShape) _spriteShape = GetComponent<SpriteShapeController>();
        }

        [Button]
        public void Generate()
        {
            if (!_spriteShape || !_spawnParent || _cornerVariants.Count == 0) return;

            ClearOldChildren();

            var spline = _spriteShape.spline;
            int count = spline.GetPointCount();
            if (count < 3) return;

            for (int i = 0; i < count; i++)
            {
                Vector2 previous = spline.GetPosition((i - 1 + count) % count);
                Vector2 corner = spline.GetPosition(i);
                Vector2 next = spline.GetPosition((i + 1) % count);
                TrySpawn(i, previous, corner, next);
            }
        }

        private void TrySpawn(int index, Vector2 previous, Vector2 corner, Vector2 next)
        {
            Vector2 inDirection = (corner - previous).normalized;
            Vector2 outDirection = (next - corner).normalized;
            if (inDirection.sqrMagnitude < MinLength || outDirection.sqrMagnitude < MinLength) return;

            Vector2 localNormal = new Vector2(-inDirection.y, inDirection.x) + new Vector2(-outDirection.y, outDirection.x);
            if (localNormal.sqrMagnitude < MinLength) return;
            localNormal.Normalize();

            var shape = _spriteShape.transform;
            Vector2 worldNormal = ((Vector2)shape.TransformDirection(localNormal)).normalized;
            float dotDown = Vector2.Dot(worldNormal, Vector2.down);
            if (dotDown < _bottomDotThreshold) return;
            if (HasSlantBelow(shape.TransformDirection(previous - corner)) || HasSlantBelow(shape.TransformDirection(next - corner))) return;

            var sprite = PickSprite(dotDown);
            if (!sprite) return;

            Vector2 tangent = new Vector2(localNormal.y, -localNormal.x);
            Vector2 localPosition = corner + localNormal * _pushOut + tangent * (_sideDeflect * worldNormal.x) + _extraOffset;

            var decoration = new GameObject($"CornerDeco_{index}{ChildTag}");
            decoration.transform.SetParent(_spawnParent, false);
            decoration.transform.position = shape.TransformPoint(localPosition);

            var scale = _baseScale;
            if (_mirrorOnLeft && worldNormal.x < 0f) scale.x = -scale.x;
            decoration.transform.localScale = scale;

            var spriteRenderer = decoration.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingLayerName = _sortingLayerName;
            spriteRenderer.sortingOrder = _sortingOrder;
        }

        private bool HasSlantBelow(Vector2 edge)
        {
            edge.Normalize();
            return edge.y < -DescendingEpsilon && Mathf.Abs(edge.x) > _maxSlantBelow;
        }

        private Sprite PickSprite(float dotDown)
        {
            Sprite best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var variant in _cornerVariants)
            {
                if (variant == null || !variant.sprite) continue;
                float score = Mathf.Abs(variant.targetDotDown - dotDown);
                if (score >= bestScore) continue;
                bestScore = score;
                best = variant.sprite;
            }

            return best;
        }

        private void ClearOldChildren()
        {
            for (int i = _spawnParent.childCount - 1; i >= 0; i--)
            {
                var child = _spawnParent.GetChild(i).gameObject;
                if (!child.name.Contains(ChildTag)) continue;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }
    }
}
