using UnityEngine;

namespace Scripts.UI
{
    [CreateAssetMenu(menuName = "HonkShot/Potion Style")]
    public sealed class PotionStyleSO : ScriptableObject
    {
        [Header("Artwork in native pixels")]
        [SerializeField] private Sprite _glass;
        [SerializeField] private Sprite _paper;
        [Tooltip("Distance from the bottom of the glass to the bottom of the paper.")]
        [SerializeField, Min(0)] private int _labelBottom = 21;
        [SerializeField] private Vector2Int _iconBounds = new(85, 74);

        [System.Serializable]
        public struct Wave
        {
            [SerializeField] private float _amplitude;
            [SerializeField] private float _depth;
            [SerializeField] private float _frequency;
            [SerializeField] private float _speed;

            public float Depth => _depth;

            public Wave(float amplitude, float depth, float frequency, float speed)
            {
                _amplitude = amplitude;
                _depth = depth;
                _frequency = frequency;
                _speed = speed;
            }

            public float Height(float across, float time, int slot) =>
                _amplitude * Mathf.Sin(across * _frequency + time * _speed + slot);
        }

        [Header("Liquid")]
        [SerializeField, Range(1, 60)] private int _liquidFramesPerSecond = 30;
        [SerializeField] private Wave _frontWave = new(1.72f, 5, 4.2f, -1.58f);
        [SerializeField] private Wave _backWave = new(2.1f, 6, 3.4f, 1.32f);
        [SerializeField] private Color32 _body = new(233, 92, 98, 255);
        [SerializeField] private Color32 _rearWave = new(135, 45, 80, 255);
        [SerializeField] private Color32 _highlight = new(255, 146, 129, 255);
        [SerializeField] private Color32 _crest = new(255, 224, 168, 255);
        [Tooltip("Fraction of the detected interior height filled with liquid.")]
        [SerializeField, Range(0, 1)] private float _fillFraction = .575f;
        [Tooltip("Optional override in pixels from the sprite bottom. Zero uses Fill Fraction.")]
        [SerializeField, Min(0)] private int _fillHeight;
        [Tooltip("Extra empty pixels above the inside floor of the bottle.")]
        [SerializeField, Min(0)] private int _baseInset;
        [Tooltip("Extra empty pixels inside each glass wall.")]
        [SerializeField, Min(0)] private int _wallInset;
        [SerializeField, Range(0, 3)] private float _waveHeight = 1;
        [SerializeField, Range(0, 3)] private float _waveSpeed = 1;
        [SerializeField, Range(0, 3)] private float _slosh = 1;

        [SerializeField, Range(0, 20)] private float _tiltPixels = 16;
        [SerializeField, Min(.05f)] private float _settleDuration = .85f;
        [Header("Bubbles")]
        [Tooltip("Start and end heights as fractions of the liquid depth.")]
        [SerializeField] private Vector2 _bubbleTravel = new(.15f, .75f);
        [SerializeField, Range(0, 32)] private int _bubbleCount = 6;
        [SerializeField, Range(1, 12)] private int _bubbleRadius = 3;
        [SerializeField, Range(.02f, 1)] private float _cyclesPerSecond = .237f;

        [Header("Motion in pixels")]
        [SerializeField, Range(0, 60)] private float _hoverLift = 18;
        [SerializeField, Min(.01f)] private float _hoverDuration = .28f;
        [SerializeField] private DG.Tweening.Ease _hoverEase = DG.Tweening.Ease.OutCubic;
        [SerializeField, Range(0, 15)] private float _bobHeight = 3;
        [SerializeField, Min(0)] private float _bobSpeed = 1.65f;

        [SerializeField] private float _bobPhaseOffset = 2;
        [Header("Selection highlight")]
        [SerializeField, Min(0)] private float _twinkleSpeed = .65f;
        [SerializeField] private AnimationCurve _twinkle = new(new Keyframe(0, 1), new Keyframe(.5f, .45f), new Keyframe(1, 1));

        public int LabelBottom => _labelBottom;
        public Vector2Int IconBounds => _iconBounds;
        public int LiquidFramesPerSecond => _liquidFramesPerSecond;
        public Wave FrontWave => _frontWave;
        public Wave BackWave => _backWave;
        public Color32 Body => _body;
        public Color32 RearWave => _rearWave;
        public Color32 Highlight => _highlight;
        public Color32 Crest => _crest;
        public float WaveHeight => _waveHeight;
        public float WaveSpeed => _waveSpeed;
        public float Slosh => _slosh;
        public float TiltPixels => _tiltPixels;
        public float SettleDuration => _settleDuration;
        public Vector2 BubbleTravel => _bubbleTravel;
        public int BubbleCount => _bubbleCount;
        public int BubbleRadius => _bubbleRadius;
        public float CyclesPerSecond => _cyclesPerSecond;
        public float HoverLift => _hoverLift;
        public float HoverDuration => _hoverDuration;
        public DG.Tweening.Ease HoverEase => _hoverEase;
        public float BobHeight => _bobHeight;
        public float BobSpeed => _bobSpeed;
        public float BobPhaseOffset => _bobPhaseOffset;
        public float TwinkleSpeed => _twinkleSpeed;
        public AnimationCurve Twinkle => _twinkle;
        public Sprite Glass => _glass;
        public Sprite Paper => _paper;
        public int BaseInset => _baseInset;
        public int WallInset => _wallInset;
        public int Width => _glass ? (int)_glass.rect.width : 0;
        public int Height => _glass ? (int)_glass.rect.height : 0;
        internal int FillLevel(int bottom, int top) => _fillHeight > 0
            ? Mathf.Clamp(_fillHeight, bottom, top)
            : Mathf.RoundToInt(Mathf.Lerp(bottom, top, _fillFraction));

        private void OnValidate()
        {
            _iconBounds = Vector2Int.Max(Vector2Int.one, _iconBounds);
        }
    }
}
