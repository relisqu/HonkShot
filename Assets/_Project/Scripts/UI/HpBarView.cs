using DG.Tweening;
using Scripts.Health;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public class HpBarView : MonoBehaviour
    {
        private const float ChangeEpsilon = 0.0001f;

        [SerializeField] private HealthController _health;
        [SerializeField] private Slider _hpSlider;
        [SerializeField] private Image _trailImage;
        [SerializeField] private RectTransform _shakeTarget;

        [Header("Main fill")]
        [SerializeField] private float _dropDuration = 0.08f;
        [SerializeField] private float _healDuration = 0.35f;

        [Header("Damage trail")]
        [SerializeField] private float _bigDamageThreshold = 0.3f;
        [SerializeField] private float _smallDrainSpeed = 8f;
        [SerializeField] private float _holdTime = 0.12f;
        [SerializeField] private float _holdTimePerBar = 0.6f;
        [SerializeField] private float _minDrainSpeed = 0.6f;
        [SerializeField] private float _drainSpeedPerGap = 3f;
        [SerializeField] private Color _trailFlashColor = Color.white;
        [SerializeField] private Color _trailColor = new(1f, 1f, 1f, 0.85f);

        [Header("Shake")]
        [SerializeField] private float _shakeThreshold = 0.1f;
        [SerializeField] private float _maxShakeDamage = 0.5f;
        [SerializeField] private float _minShakeStrength = 4f;
        [SerializeField] private float _maxShakeStrength = 14f;
        [SerializeField] private float _shakeDuration = 0.25f;
        [SerializeField] private int _shakeVibrato = 18;

        private float _lastHealth;
        private float _trail;
        private float _appliedTrail = -1f;
        private float _holdUntil;
        private bool _bigStreak;
        private Tween _fillTween;
        private Tween _flashTween;
        private Tween _shakeTween;
        private Vector2 _shakeRestPosition;

        private float CurrentHealth => Mathf.Clamp01(_health.RemainingHealthPercentage);

        private void Start()
        {
            _lastHealth = CurrentHealth;
            _trail = _lastHealth;
            _hpSlider.value = _lastHealth;
            _trailImage.color = _trailColor;
            if (_shakeTarget) _shakeRestPosition = _shakeTarget.anchoredPosition;
            ApplyTrail();
        }

        private void OnDestroy()
        {
            _fillTween?.Kill();
            _flashTween?.Kill();
            _shakeTween?.Kill();
        }

        private void Update()
        {
            float health = CurrentHealth;
            if (health < _lastHealth - ChangeEpsilon) ShowDamage(_lastHealth - health, health);
            else if (health > _lastHealth + ChangeEpsilon) ShowHeal(health);
            _lastHealth = health;

            DrainTrail();
            ApplyTrail();
        }

        private void DrainTrail()
        {
            float fill = _hpSlider.value;
            if (_trail <= fill)
            {
                _trail = fill;
                return;
            }

            if (Time.unscaledTime < _holdUntil) return;
            float speed = _bigStreak ? Mathf.Max(_minDrainSpeed, (_trail - fill) * _drainSpeedPerGap) : _smallDrainSpeed;
            _trail = Mathf.MoveTowards(_trail, fill, speed * Time.unscaledDeltaTime);
        }

        private void ShowDamage(float damage, float health)
        {
            _trail = Mathf.Max(_trail, _hpSlider.value);
            float streak = _trail - health;
            _bigStreak = streak >= _bigDamageThreshold;
            float hold = _bigStreak ? _holdTime + streak * _holdTimePerBar : 0f;
            _holdUntil = Time.unscaledTime + hold;

            _fillTween?.Kill();
            _fillTween = _hpSlider.DOValue(health, _dropDuration).SetEase(Ease.OutQuad).SetUpdate(true);

            _flashTween?.Kill();
            _trailImage.color = _trailFlashColor;
            _flashTween = _trailImage.DOColor(_trailColor, hold).SetUpdate(true);

            if (damage >= _shakeThreshold) Shake(damage);
        }

        private void ShowHeal(float health)
        {
            _fillTween?.Kill();
            _fillTween = _hpSlider.DOValue(health, _healDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void Shake(float damage)
        {
            if (!_shakeTarget) return;
            float strength = Mathf.Lerp(_minShakeStrength, _maxShakeStrength,
                Mathf.InverseLerp(_shakeThreshold, _maxShakeDamage, damage));
            _shakeTween?.Kill();
            _shakeTarget.anchoredPosition = _shakeRestPosition;
            _shakeTween = _shakeTarget.DOShakeAnchorPos(_shakeDuration, strength, _shakeVibrato)
                .SetUpdate(true)
                .OnComplete(ShakeTween_Completed);
        }

        private void ShakeTween_Completed()
        {
            _shakeTarget.anchoredPosition = _shakeRestPosition;
        }

        private void ApplyTrail()
        {
            if (Mathf.Approximately(_trail, _appliedTrail)) return;
            _appliedTrail = _trail;
            var rect = _trailImage.rectTransform;
            rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(_trail, rect.anchorMax.y);
        }
    }
}
