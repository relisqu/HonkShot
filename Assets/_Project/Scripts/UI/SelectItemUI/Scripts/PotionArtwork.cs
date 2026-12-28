using UnityEngine;
using static UnityEngine.Mathf;

namespace Scripts.UI
{
    // Cache glass + paper independently so a reroll only reads the new item icon.
    internal sealed class PotionArtwork
    {
        private readonly Color32[] _base;
        public Color32[] Pixels { get; }
        public GlassInterior Interior { get; private set; }
        public int Width { get; }
        public int Height { get; }
        private Sprite _glass, _paper, _icon;
        private Vector2Int _bounds;
        private int _bottom;

        public PotionArtwork(int width, int height)
        {
            Width = width;
            Height = height;
            _base = new Color32[width * height];
            Pixels = new Color32[_base.Length];
        }

        public void Prepare(PotionStyleSO style, Sprite icon)
        {
            if (_glass != style.Glass || _paper != style.Paper || _bottom != style.LabelBottom)
            {
                bool glassChanged = _glass != style.Glass;
                _glass = style.Glass;
                _paper = style.Paper;
                _bottom = style.LabelBottom;
                System.Array.Clear(_base, 0, _base.Length);
                Stamp(_base, _glass, Width, Height, 0);
                if (glassChanged) Interior = new GlassInterior(_base, Width, Height);
                if (_paper) Stamp(_base, _paper, (int)_paper.rect.width, (int)_paper.rect.height, _bottom);
            }
            else if (_icon == icon && _bounds == style.IconBounds) return;

            _icon = icon;
            _bounds = style.IconBounds;
            System.Array.Copy(_base, Pixels, Pixels.Length);
            int center = _paper ? _bottom + (int)_paper.rect.height / 2 : Height / 4;
            if (!icon)
            {
                DrawQuestionMark(center);
                return;
            }
            var size = icon.rect.size;
            float scale = Min(_bounds.x / size.x, _bounds.y / size.y);
            int height = Max(1, RoundToInt(size.y * scale));
            Stamp(Pixels, icon, Max(1, RoundToInt(size.x * scale)), height, center - height / 2);
        }

        private void DrawQuestionMark(int center)
        {
            string[] mark = { "01110", "10001", "00001", "00110", "00100", "00000", "00100" };
            int cell = Clamp(Min(_bounds.x / 5, _bounds.y / 7), 1, 6);
            for (int j = 0; j < 7 * cell; j++)
            for (int k = 0; k < 5 * cell; k++)
            {
                int x = (Width - 5 * cell) / 2 + k, y = center + (7 * cell - 1) / 2 - j;
                if ((uint)x < Width && (uint)y < Height && mark[j / cell][k / cell] == '1')
                    Pixels[y * Width + x] = new Color32(76, 34, 48, 255);
            }
        }

        // Assets can be non-readable. Copy just this sprite at its native
        // resolution when the offer changes, without changing icon import settings.
        private void Stamp(Color32[] destination, Sprite sprite, int width, int height, int bottom)
        {
            Rect rect = sprite.rect;
            var source = sprite.texture;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary((int)rect.width, (int)rect.height, 0, RenderTextureFormat.ARGB32);
            var copy = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                var uv = new Vector2(1f / source.width, 1f / source.height);
                Graphics.Blit(source, target, rect.size * uv, rect.position * uv);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                var pixels = copy.GetPixels32();
                for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                {
                    int x = (2 * col + 1) * copy.width / (2 * width);
                    int y = (2 * row + 1) * copy.height / (2 * height);
                    var pixel = pixels[y * copy.width + x];
                    int dx = (Width - width) / 2 + col, dy = bottom + row;
                    if (pixel.a >= 128 && (uint)dx < Width && (uint)dy < Height)
                        destination[dy * Width + dx] = pixel;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (Application.isPlaying) Object.Destroy(copy);
                else Object.DestroyImmediate(copy);
            }
        }
    }
}
