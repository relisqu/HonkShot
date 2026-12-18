using UnityEngine;
using static UnityEngine.Mathf;

namespace Scripts.UI
{
    // Compose at the same pixel density as the portal, then shrink the whole
    // bottle as one sprite during the dive. Rows start at the base of the flask.
    internal sealed class PotionBottle
    {
        public const int Width = 188, Height = 287;
        public readonly Color32[] Pixels = new Color32[Width * Height];
        private readonly Color32[] _art = new Color32[Width * Height];
        private readonly int[] _left = new int[Height], _right = new int[Height];
        private readonly float[] _front = new float[Width], _back = new float[Width];
        private float _lift, _speed, _velocity, _tilt, _rate, _bubbleShift;
        private Sprite _icon, _glass, _label;

        // Assets can be non-readable. Copy just this sprite at its native
        // resolution when the offer changes, without changing icon import settings.
        private void Stamp(Sprite sprite, int width, int height, int bottom)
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
                    if (pixel.a >= 128)
                        _art[(bottom + row) * Width + (Width - width) / 2 + col] = pixel;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(copy);
            }
        }

        public void Prepare(ItemSelectionSlotUI slot)
        {
            if (_glass == slot.Glass && _label == slot.Paper && _icon == slot.PlayerItemSO.icon) return;
            _glass = slot.Glass;
            _label = slot.Paper;
            _icon = slot.PlayerItemSO.icon;
            System.Array.Clear(_art, 0, _art.Length);
            Stamp(_glass, Width, Height, 0);
            for (int j = 0; j < Height; j++)
            {
                int start = j * Width, left = 0, right = Width - 1;
                while (left < Width && _art[start + left].a == 0) left++;
                while (right >= 0 && _art[start + right].a == 0) right--;
                _left[j] = left;
                _right[j] = right;
            }

            Stamp(_label, 126, 94, 21);
            if (_icon)
            {
                var size = _icon.rect.size;
                float scale = Min(85 / size.x, 74 / size.y);
                int height = Max(1, RoundToInt(size.y * scale));
                Stamp(_icon, Max(1, RoundToInt(size.x * scale)), height, 68 - height / 2);
            }
            else
            {
                string[] mark = { "01110", "10001", "00001", "00110", "00100", "00000", "00100" };
                for (int j = 0; j < 42; j++)
                for (int k = 0; k < 30; k++)
                    if (mark[j / 6][k / 6] == '1') _art[(88 - j) * Width + 79 + k] = new Color32(76, 34, 48, 255);
            }
        }

        public float Advance(bool selected, float dt)
        {
            float target = selected ? 1 : 0;
            if (dt > .25f)
            {
                _lift = target;
                _speed = _velocity = _tilt = _rate = _bubbleShift = 0;
                return _lift;
            }
            // Drive slosh with the acceleration of the unsnapped bottle.
            int steps = Max(1, CeilToInt(dt * 120));
            float h = dt / steps;
            for (int n = 0; n < steps; n++)
            {
                _speed += (225 * (target - _lift) - 30 * _speed) * h;
                _lift += _speed * h;
                _bubbleShift = _bubbleShift * Exp(-4 * h) + 4.5f * _speed * h;
                // This flask moves 18 native pixels, or nine V24 wave units.
                float velocity = -9 * _speed;
                _rate += (velocity - _velocity) * .98f;
                _velocity = velocity;
                _rate -= (145 * _tilt + 8 * _rate) * h;
                _tilt += _rate * h;
            }
            return _lift;
        }

        public void Paint(int i, float time, Color32 dark, Color32 mid, Color32 light, Color32 shine)
        {
            float tilt = 8 * (float)System.Math.Tanh(_tilt / 8);
            float motion = Clamp01(Sqrt(_tilt * _tilt + _rate * _rate / 144) / 6);
            for (int k = 0; k < Width; k++)
            {
                // The inside of the flask spans about 120 pixels at the fill line.
                float offset = (k - (Width - 1) * .5f) / 2.3f;
                float x = Clamp(offset / 26, -1, 1);
                float depth = Sqrt(1 - x * x);
                float level = 125 + 2 * tilt * x;
                _front[k] = level - 5 * depth + (1.72f + motion * 2.5f) * Sin(offset * .162f - time * 1.58f + i * 2);
                _back[k] = Max(_front[k] + 1.2f, level + 6 * depth +
                    (2.1f + motion * 2.9f) * Sin(offset * .132f + time * 1.32f + i));
            }
            System.Array.Copy(_art, Pixels, Pixels.Length);
            for (int j = 10; j < 150; j++)
            for (int k = _left[j] + 6; k <= _right[j] - 6; k++)
            {
                int index = j * Width + k;
                if (_art[index].a != 0) continue;
                if (j <= _front[k])
                    Pixels[index] = j > _front[k] - 1 ? light : mid;
                else if (j <= _back[k])
                    Pixels[index] = j > _back[k] - 1 ? shine : dark;
            }
            Bubbles(i, time, light);
        }

        private void Bubbles(int i, float time, Color32 light)
        {
            for (int n = 0; n < 6; n++)
            {
                float clock = time * (.237f + .009f * Cos(i * 3)) + n / 6f + i * .31f;
                int cycle = FloorToInt(clock);
                float age = clock - cycle;
                float seed = n * 2.4f + 4.13f * cycle + 1.7f * i;
                int side = n % 2 == 0 ? -1 : 1;
                // Use the conical flask's V24 paths for all three copies of the
                // supplied glass. Some bubbles cross the center behind the label.
                bool center = (n + cycle + i) % 6 == 0;
                float start = center ? 5 * Sin(seed) : side * (25 + 1.3f * Sin(seed));
                float end = center ? side * 19 : side * ((n + 2 * cycle + i) % 3 == 0 ? -5 : 21 + 1.5f * Sin(seed));
                float drift = age * (1.5f - .5f * age);
                float unit = 125f / 44; // Source waterline in V24 was 44 pixels above the base.
                int cx = RoundToInt((Width - 1) * .5f + unit * Lerp(start, end, drift));
                int cy = RoundToInt(unit * (10 + 24 * age + _bubbleShift));
                int r = n % 3 == 0 ? 6 : 3;
                float opacity = Clamp01(Min(Min(age * 12, (1 - age) * 9), (_front[cx] - cy - r) / 5));
                if (opacity <= 0) continue;
                for (int j = cy - r; j <= cy + r; j++)
                for (int k = cx - r; k <= cx + r; k++)
                {
                    int index = j * Width + k;
                    if (_art[index].a != 0 || Pixels[index].a == 0 || j >= _front[k] - 1) continue;
                    if ((k - cx) * (k - cx) + (j - cy) * (j - cy) <= r * (r + 1))
                        Pixels[index] = Color32.Lerp(Pixels[index], light, opacity);
                }
            }
        }
    }
}
