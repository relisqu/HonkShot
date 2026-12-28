using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public class PotionPortal : MonoBehaviour
    {
        [SerializeField] private PortalStyleSO _style;
        [SerializeField] private PortalBackground _background;
        [SerializeField] private PortalEffects _effects;
        [SerializeField] private RectTransform _bottleGroup;
        [SerializeField] private Image _rerollIcon;

        private RectTransform _panel;
        private Vector2 _lastBounds;
        private float _pixelSize;
        private float _coverRadius;
        private bool _isInitialized;

        public PortalStyleSO Style => _style;

        public void Open()
        {
            gameObject.SetActive(true);
            if (_isInitialized) return;

            _panel = (RectTransform)transform;
            _background.Initialize(_style.Ink);
            _effects.Initialize();
            _isInitialized = true;
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Resize(Vector2 bounds)
        {
            _lastBounds = bounds;
            _pixelSize = PotionCanvas.PixelSize(bounds);
            var grid = PotionCanvas.GridSize(bounds, _pixelSize);
            _coverRadius = grid.magnitude * _style.CoverRadiusFactor;
            _background.Resize(grid, _pixelSize);
            _effects.Resize(_pixelSize);
            _rerollIcon.rectTransform.sizeDelta = _rerollIcon.sprite.rect.size * _pixelSize;
            _bottleGroup.localScale = Vector3.one * _pixelSize;
        }

        internal float Render(PotionBottleView[] slots, int count, int selectedIndex, float time, float elapsed)
        {
            var bounds = _panel.rect.size;
            if (bounds.x <= 0 || bounds.y <= 0) return 0;
            if (bounds != _lastBounds) Resize(bounds);

            var transition = new PortalTransition(_style, elapsed, _coverRadius);
            _effects.Display(transition, _pixelSize);

            var rotationTime = time + _style.DiveSpin * _style.SpinCurve.Evaluate(transition.Dive);
            _background.Draw(rotationTime * _style.RotationSpeed, transition);

            var layout = GetLayout(slots, count);
            for (int index = 0; index < count; index++)
            {
                slots[index].Draw(_style, transition, layout, index, index == selectedIndex, time);
            }

            return 1 - transition.Fade;
        }

        private BottleLayout GetLayout(PotionBottleView[] slots, int count)
        {
            float width = 1;
            float height = 1;
            for (int index = 0; index < count; index++)
            {
                var bottle = slots[index].Style;
                width = Mathf.Max(width, bottle.Width);
                height = Mathf.Max(height, bottle.Height);
            }

            return new BottleLayout(count, _style.Spacing, width, height, _style.MaxRowSize);
        }
    }
}
