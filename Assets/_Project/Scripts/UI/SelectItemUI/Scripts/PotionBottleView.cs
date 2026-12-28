using System;
using DG.Tweening;
using Scripts.Items.PlayerItemManager;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Scripts.UI
{
    public sealed class PotionBottleView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
    {
        [SerializeField] private PotionStyleSO _style;
        [SerializeField] private RectTransform _focusArt;
        [SerializeField] private RawImage _glass;
        [SerializeField] private RawImage _shadow;
        private Texture2D _texture;
        private int _paintedFrame = -1;
        private Image[] _decorations;
        private PotionBottle _bottle;
        private Sequence _hoverTween;
        private bool _focused;
        private float _lift;
        private float _slosh;

        public event Action<PotionBottleView> OnSelected;
        public event Action<PotionBottleView> OnHovered;

        public PlayerItemSO PlayerItemSO { get; private set; }
        public PotionStyleSO Style => _style;

        public void Setup(PlayerItemSO item)
        {
            _paintedFrame = -1;
            PlayerItemSO = item;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) OnSelected?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData e) => OnHovered?.Invoke(this);

        internal void SetFocus(bool selected, bool instant)
        {
            if (!instant && selected == _focused) return;
            _focused = selected;
            _hoverTween?.Kill();
            float target = selected ? 1 : 0;
            if (instant)
            {
                _lift = target;
                _slosh = 0;
                return;
            }

            float impulse = (target - _lift) * _style.Slosh;
            _hoverTween = DOTween.Sequence().SetUpdate(true).SetAutoKill(false);
            _hoverTween.Append(DOTween.To(() => _lift, value => _lift = value, target, _style.HoverDuration)
                .SetEase(_style.HoverEase));
            _hoverTween.Join(DOVirtual.Float(impulse, 0, _style.SettleDuration, value => _slosh = value)
                .SetEase(Ease.OutElastic));
        }

        private void OnDisable()
        {
            _hoverTween?.Kill();
            _hoverTween = null;
        }

        internal void Draw(PortalStyleSO portal, PortalTransition frame,
            BottleLayout layout, int index, bool selected, float time)
        {
            if (!_style.Glass) return;
            if (_bottle == null || _bottle.Width != _style.Width || _bottle.Height != _style.Height)
                PrepareTexture();

            float home = layout.Center(index);
            float scale = layout.Scale;
            PositionHitArea(portal, layout, home);
            bool showFocus = frame.Idle && selected;
            if (_focusArt.gameObject.activeSelf != showFocus) _focusArt.gameObject.SetActive(showFocus);

            float dive = frame.BottleProgress(selected);
            _shadow.enabled = frame.Idle;
            _glass.enabled = dive < 1;
            if (!_glass.enabled) return;
            float x = Lerp(home, PotionCanvas.CenterX, dive);
            float bob = _style.BobHeight * Sin(_style.BobSpeed * time + index * _style.BobPhaseOffset);
            float hoverOffset = scale * (bob - _style.HoverLift * _lift) - portal.GapAbovePortal;
            float y = frame.CenterY + Lerp(hoverOffset, portal.SinkDistance, dive);
            y = Round(y - (selected ? frame.Hop : 0));

            if (frame.Idle)
            {
                var shadow = (portal.ShadowRadius - portal.ShadowShrink * _lift) * scale;
                _shadow.color = portal.Ink;
                Place(_shadow.rectTransform, home, portal.RestY, shadow * 2);
                if (showFocus) PositionFocusArt(y, scale, time);
                UpdateLiquid(index, time);
            }
            Vector2 size = new Vector2(_style.Width, _style.Height) * (scale * (1 - dive));
            Place(_glass.rectTransform, x, y, size);
        }

        // The UI and hover tweens can run faster than the pixel animation.
        private void UpdateLiquid(int index, float time)
        {
            int frame = FloorToInt(time * _style.LiquidFramesPerSecond);
            if (_paintedFrame == frame) return;
            _paintedFrame = frame;
            _bottle.Paint(index, time, _style, PlayerItemSO.icon, _slosh);
            _texture.SetPixels32(_bottle.Pixels);
            _texture.Apply(false);
        }

        private void PrepareTexture()
        {
            _paintedFrame = -1;
            _bottle = new PotionBottle(_style);
            if (_texture) Destroy(_texture);
            _texture = new Texture2D(_style.Width, _style.Height, TextureFormat.RGBA32, false)
            {
                name = "Potion contents",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _glass.uvRect = new Rect(0, 0, 1, 1);
            _glass.texture = _texture;
        }

        private void OnDestroy()
        {
            if (_texture) Destroy(_texture);
        }

        private void Place(RectTransform image, float x, float y, Vector2 size)
        {
            var hit = (RectTransform)transform;
            int width = RoundToInt(size.x);
            // Center odd-width sprites between pixels so their edges stay on the grid.
            var center = new Vector2(Round(x) - PotionCanvas.CenterX + (width % 2) * .5f,
                PotionCanvas.CenterY - Round(y));
            image.anchoredPosition = center - hit.anchoredPosition;
            image.sizeDelta = new Vector2(width, Round(size.y));
        }

        private void PositionHitArea(PortalStyleSO portal, BottleLayout layout, float home)
        {
            float scale = layout.Scale;
            float rest = portal.RestY - portal.GapAbovePortal;
            var hit = (RectTransform)transform;
            hit.anchorMin = hit.anchorMax = hit.pivot = Vector2.one * .5f;
            hit.sizeDelta = new Vector2(Min(layout.Spacing, (_style.Width + 2 * portal.HitPadding.x) * scale),
                (_style.Height + 2 * portal.HitPadding.y) * scale);
            hit.anchoredPosition = new Vector2(home - PotionCanvas.CenterX,
                Round(PotionCanvas.Height / 2f - rest + (_style.Height + _style.HoverLift) * scale * .5f));
        }

        private void PositionFocusArt(float bottom, float scale, float time)
        {
            var hitArea = (RectTransform)transform;
            float localBottom = PotionCanvas.Height / 2f - bottom - hitArea.anchoredPosition.y;
            _focusArt.anchoredPosition = Vector2.up * localBottom;
            _focusArt.sizeDelta = new Vector2(_style.Width, _style.Height);
            _focusArt.localScale = Vector3.one * scale;

            _decorations ??= _focusArt.GetComponentsInChildren<Image>();
            for (int index = 0; index < _decorations.Length; index++)
            {
                Color tint = _style.Highlight;
                float phase = Repeat(time * _style.TwinkleSpeed + (float)index / _decorations.Length, 1);
                tint.a *= _style.Twinkle.Evaluate(phase);
                _decorations[index].color = tint;
            }
        }
    }

    internal readonly struct BottleLayout
    {
        private readonly int _count;
        public float Scale { get; }
        public float Spacing { get; }

        public BottleLayout(int count, float spacing, float maxWidth, float maxHeight, Vector2 maxRowSize)
        {
            _count = count;
            // Leave the two outside lanes clear for reroll and pointer movement.
            Scale = Min(1, Min(maxRowSize.x / (maxWidth + spacing * (count - 1)), maxRowSize.y / maxHeight));
            Spacing = spacing * Scale;
        }

        public float Center(int index) => PotionCanvas.CenterX + (index - (_count - 1) * .5f) * Spacing;
    }
}
