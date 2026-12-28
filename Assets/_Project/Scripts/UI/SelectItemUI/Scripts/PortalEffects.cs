using Coffee.UIExtensions;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public class PortalEffects : MonoBehaviour
    {
        [SerializeField] private Image _sky;
        [SerializeField] private CanvasGroup _backgroundParticles;
        [SerializeField] private CanvasGroup _foregroundParticles;
        [SerializeField] private UIParticle _selectionSparks;

        private float _particleScale;
        private float _previousProgress;
        private bool _isPlayingBurst;

        internal void Initialize()
        {
            PotionParticleGrid.AttachToRenderers(_backgroundParticles.transform);
            PotionParticleGrid.AttachToRenderers(_foregroundParticles.transform);
            PotionParticleGrid.AttachToRenderers(_selectionSparks.transform);
        }

        internal void Resize(float pixelSize)
        {
            _particleScale = pixelSize / PotionParticleGrid.UnitsPerPixel;
            _backgroundParticles.transform.localScale = Vector3.one * _particleScale;
            _foregroundParticles.transform.localScale = Vector3.one * _particleScale;
        }

        internal void Display(PortalTransition transition, float pixelSize)
        {
            _sky.enabled = !transition.Revealing;
            _backgroundParticles.alpha = 1 - transition.Fade;
            _foregroundParticles.alpha = 1 - transition.Fade;

            if (transition.Idle || transition.Covered || transition.Revealing)
            {
                if (_selectionSparks.gameObject.activeSelf)
                    _selectionSparks.gameObject.SetActive(false);

                _previousProgress = 0;
                _isPlayingBurst = false;
                return;
            }

            UpdateSelectionSparks(transition, pixelSize);
        }

        private void UpdateSelectionSparks(PortalTransition transition, float pixelSize)
        {
            var position = (PotionCanvas.CenterY - transition.CenterY) * pixelSize;
            var scale = new Vector3(1, transition.Aspect, 1);
            _selectionSparks.rectTransform.anchoredPosition = Vector2.up * position;
            _selectionSparks.transform.localScale = scale * _particleScale;

            var progress = transition.Dive - _previousProgress;
            _previousProgress = transition.Dive;
            _selectionSparks.timeScaleMultiplier = Time.unscaledDeltaTime > 0
                ? Mathf.Max(0, progress) * PortalStyleSO.DefaultDiveDuration / Time.unscaledDeltaTime
                : 0;

            if (_isPlayingBurst) return;

            _isPlayingBurst = true;
            _selectionSparks.gameObject.SetActive(true);
            _selectionSparks.Play();
        }
    }
}
