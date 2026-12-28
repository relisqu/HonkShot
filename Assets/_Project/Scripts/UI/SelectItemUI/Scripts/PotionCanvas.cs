using UnityEngine;

namespace Scripts.UI
{
    // The pixel grid is shared by ordinary UI images, particles and the portal material.
    internal static class PotionCanvas
    {
        public const int Width = 960, Height = 540;
        public const int CenterX = Width / 2, CenterY = Height / 2;
        private const int HorizontalBleed = 60;

        public static float PixelSize(Vector2 bounds) =>
            Mathf.Min(bounds.x / (Width - HorizontalBleed), bounds.y / Height);

        public static Vector2 GridSize(Vector2 bounds, float pixelSize)
        {
            // Even dimensions keep the middle of the portal on a pixel boundary.
            var half = bounds / (2 * pixelSize);
            return 2 * new Vector2(Mathf.Ceil(half.x - .0001f), Mathf.Ceil(half.y - .0001f));
        }
    }
}
