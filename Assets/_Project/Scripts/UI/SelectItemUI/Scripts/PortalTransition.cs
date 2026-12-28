using static UnityEngine.Mathf;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif

namespace Scripts.UI
{
    // Sample all layers at the same instant, including the full-cover room change.
    internal readonly struct PortalTransition
    {
        private const float OpenY = PotionCanvas.CenterY;

        public float Dive { get; }
        public float Fade { get; }
        public float Exit { get; }
        public float CenterY { get; }
        public float Aspect { get; }
        public float Scale { get; }
        public float Hole { get; }
        public float Hop { get; }
        public bool Covered { get; }
        public bool Revealing { get; }
        public bool Idle => Dive < 0;
        private readonly PortalStyleSO _style;

        public PortalTransition(PortalStyleSO style, float elapsed, float radius)
        {
            _style = style;
            Dive = elapsed < 0 ? -1 : Clamp01(elapsed / style.DiveDuration);
            Fade = style.Fade.Evaluate(Dive);
            Hop = style.SelectionLift * style.SelectionHop.Evaluate(Dive);
            Revealing = elapsed >= style.RevealAt;
            Covered = elapsed >= style.DiveDuration && !Revealing;
            Exit = SmoothStep(0, 1, InverseLerp(style.RevealAt, style.EndAt, elapsed));

            float rise = style.PortalRise.Evaluate(Dive);
            CenterY = Revealing ? Lerp(OpenY, style.RestY - style.RevealOffset, Exit) : Lerp(style.RestY, OpenY, rise);
            Aspect = Revealing ? 1 : Lerp(style.RestAspect, 1, rise);
            Scale = Revealing ? (1 - Exit) * (1 - Exit) : Lerp(1, style.OpenScale, rise);
            Hole = radius * (Revealing ? Scale : style.PortalOpening.Evaluate(Dive));
        }

        public float BottleProgress(bool selected) =>
            (selected ? _style.SelectedBottle : _style.OtherBottles).Evaluate(Dive);
    }
}
