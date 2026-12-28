using UnityEngine;

namespace Scripts.UI
{
    [CreateAssetMenu(menuName = "HonkShot/Portal Style")]
    public sealed class PortalStyleSO : ScriptableObject
    {
        [Header("Layout in pixels")]
        [SerializeField, Min(1)] private float _spacing = 244;
        [SerializeField, Min(0)] private float _gapAbovePortal = 12;
        [SerializeField] private Vector2 _hitPadding = new(15, 14.5f);

        [SerializeField] private Color32 _ink = RGB(0x07031b);

        [Header("Bottle layout")]
        [SerializeField] private Vector2 _maxRowSize = new(730, 287);
        [SerializeField] private Vector2 _shadowRadius = new(105, 24);
        [SerializeField] private Vector2 _shadowShrink = new(22, 7);
        [SerializeField] private float _selectionLift = 28;
        [SerializeField] private float _sinkDistance = 24;

        [Header("Spiral")]
        [SerializeField, Range(0, 4)] private float _rotationSpeed = 1;
        [Tooltip("Extra seconds of rotation during the dive.")]
        [SerializeField] private float _diveSpin = 9;

        [SerializeField, Min(.5f)] private float _coverRadiusFactor = .6f;
        [SerializeField] private float _restY = 448;
        [SerializeField, Range(.01f, 1)] private float _restAspect = .335f;
        [SerializeField, Min(.1f)] private float _openScale = 1.46f;
        [SerializeField] private float _revealOffset = 38;
        [SerializeField, Min(.01f)] private float _maxFrameTime = .05f;
        [SerializeField] private AnimationCurve _spinCurve = new(new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 3, 3));

        [Header("Transition durations in seconds")]
        public const float DefaultDiveDuration = 1.22f;
        [SerializeField, Min(.1f)] private float _diveDuration = DefaultDiveDuration;
        [SerializeField, Min(.01f)] private float _coveredDuration = .2f;
        [SerializeField, Min(.1f)] private float _revealDuration = .66f;

        [Header("Dive curves (normalized time)")]
        [SerializeField] private AnimationCurve _selectedBottle = AnimationCurve.EaseInOut(.197f, 0, .631f, 1);
        [SerializeField] private AnimationCurve _otherBottles = AnimationCurve.EaseInOut(.016f, 0, .418f, 1);
        [SerializeField] private AnimationCurve _selectionHop = new(new Keyframe(0, 0), new Keyframe(.19f, 1), new Keyframe(.38f, 0));
        [SerializeField] private AnimationCurve _fade = AnimationCurve.EaseInOut(0, 0, .393f, 1);
        [SerializeField] private AnimationCurve _portalRise = AnimationCurve.EaseInOut(.115f, 0, .885f, 1);
        [SerializeField] private AnimationCurve _portalOpening = AnimationCurve.EaseInOut(.369f, 0, 1, 1);

        public float Spacing => _spacing;
        public float GapAbovePortal => _gapAbovePortal;
        public Vector2 HitPadding => _hitPadding;
        public Color32 Ink => _ink;
        public Vector2 MaxRowSize => _maxRowSize;
        public Vector2 ShadowRadius => _shadowRadius;
        public Vector2 ShadowShrink => _shadowShrink;
        public float SelectionLift => _selectionLift;
        public float SinkDistance => _sinkDistance;
        public float RotationSpeed => _rotationSpeed;
        public float DiveSpin => _diveSpin;
        public float CoverRadiusFactor => _coverRadiusFactor;
        public float RestY => _restY;
        public float RestAspect => _restAspect;
        public float OpenScale => _openScale;
        public float RevealOffset => _revealOffset;
        public float MaxFrameTime => _maxFrameTime;
        public AnimationCurve SpinCurve => _spinCurve;
        public float DiveDuration => _diveDuration;
        public float CoveredDuration => _coveredDuration;
        public float RevealDuration => _revealDuration;
        public AnimationCurve SelectedBottle => _selectedBottle;
        public AnimationCurve OtherBottles => _otherBottles;
        public AnimationCurve SelectionHop => _selectionHop;
        public AnimationCurve Fade => _fade;
        public AnimationCurve PortalRise => _portalRise;
        public AnimationCurve PortalOpening => _portalOpening;
        public float RevealAt => Mathf.Round((DiveDuration + CoveredDuration) * 1000) / 1000;
        public float EndAt => Mathf.Round((RevealAt + RevealDuration) * 1000) / 1000;

        private static Color32 RGB(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
    }
}
