using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    // Each layer owns one static texture. Only the sampling transform changes during play.
    public sealed class PortalBackground : MonoBehaviour
    {
        [System.Serializable]
        private sealed class Layer
        {
            [SerializeField] private RawImage _image;
            [SerializeField] private float _degreesPerSecond;
            [SerializeField, Range(0, .1f)] private float _extraHeight;

            public float DegreesPerSecond => _degreesPerSecond;
            public float ExtraHeight => _extraHeight;
            public Material Material { get; private set; }

            public void Initialize(Color ink)
            {
                Material = new Material(_image.material);
                Material.SetColor(Ink, ink);
                _image.material = Material;
            }
        }

        [SerializeField] private Layer[] _layers;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Min(0)] private float _innerRadius = 32;

        [SerializeField] private Vector2 _fadeRange = new(.32f, .98f);

        private static readonly int GridSize = Shader.PropertyToID("_GridSize");
        private static readonly int Rotation = Shader.PropertyToID("_Rotation");
        private static readonly int Opening = Shader.PropertyToID("_Opening");
        private static readonly int Ink = Shader.PropertyToID("_Ink");

        internal void Initialize(Color ink)
        {
            foreach (var layer in _layers)
            {
                layer.Initialize(layer == _layers[0] ? ink : Color.clear);
            }
        }

        internal void Resize(Vector2 grid, float pixelSize)
        {
            ((RectTransform)transform).sizeDelta = grid * pixelSize;
            foreach (var layer in _layers)
                layer.Material.SetVector(GridSize, grid);
        }

        internal void Draw(float time, PortalTransition frame)
        {
            _group.alpha = 1 - SmoothFade(frame.Exit);
            float offset = Mathf.Max(0, frame.Hole - _innerRadius * frame.Scale);
            float center = frame.CenterY - PotionCanvas.CenterY;
            float inverseScale = 1 / Mathf.Max(.001f, frame.Scale);
            foreach (var layer in _layers)
            {
                float angle = time * layer.DegreesPerSecond * Mathf.Deg2Rad;
                float aspect = Mathf.Min(1, frame.Aspect + layer.ExtraHeight);
                layer.Material.SetVector(Rotation, new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), inverseScale, offset));
                layer.Material.SetVector(Opening, new Vector4(center, 1 / aspect, frame.Hole, frame.Covered ? 1 : 0));
            }
        }

        private float SmoothFade(float progress) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(_fadeRange.x, _fadeRange.y, progress));

        private void OnDestroy()
        {
            foreach (var layer in _layers)
                if (layer.Material) Destroy(layer.Material);
        }
    }
}
