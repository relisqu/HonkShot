using UnityEngine;
using static UnityEngine.Mathf;

namespace Scripts.UI
{
    // Compose glass, label, liquid and bubbles on the same grid before the portal scales the bottle.
    internal sealed class PotionBottle
    {
        private readonly PotionArtwork _art;
        private readonly float[] _front, _back;
        public int Width => _art.Width;
        public int Height => _art.Height;
        public Color32[] Pixels { get; }

        public PotionBottle(PotionStyleSO style)
        {
            _art = new PotionArtwork(style.Width, style.Height);
            Pixels = new Color32[Width * Height];
            _front = new float[Width];
            _back = new float[Width];
        }

        public void Paint(int slot, float time, PotionStyleSO style, Sprite icon, float slosh = 0)
        {
            _art.Prepare(style, icon);
            System.Array.Copy(_art.Pixels, Pixels, Pixels.Length);
            var inside = _art.Interior;
            int bottom = inside.Bottom + style.BaseInset;
            if (bottom >= inside.Top) return;
            int fill = style.FillLevel(bottom, inside.Top);
            if (fill <= bottom) return;
            var surface = inside.Rows[fill].Inset(style.WallInset);
            if (surface.Radius <= 0) return;

            TraceSurface(style, surface, fill, bottom, time, slot, slosh);
            FillGlass(style, bottom);
            DrawBubbles(style, bottom, fill, time, slot, slosh);
        }

        private void TraceSurface(PotionStyleSO style, GlassInterior.Row surface, int fill, int bottom,
            float time, int slot, float slosh)
        {
            const float FullWaveRadius = 24, FullWaveDepth = 20, MinimumSeparation = 1.2f;
            float scale = Min(1, Min(surface.Radius / FullWaveRadius, (fill - bottom) / FullWaveDepth));
            float waveTime = time * style.WaveSpeed;
            float agitation = 1 + Abs(slosh);

            for (int x = 0; x < Width; x++)
            {
                float across = Clamp((x - surface.Center) / surface.Radius, -1, 1);
                float depth = Sqrt(1 - across * across);
                float level = fill + scale * style.TiltPixels * slosh * across;
                float amplitude = scale * style.WaveHeight * agitation;
                float front = style.FrontWave.Height(across, waveTime, slot);
                float back = style.BackWave.Height(across, waveTime, slot);

                _front[x] = level + amplitude * front - scale * style.FrontWave.Depth * depth;
                _back[x] = Max(_front[x] + MinimumSeparation,
                    level + amplitude * back + scale * style.BackWave.Depth * depth);
            }
        }

        private void FillGlass(PotionStyleSO style, int bottom)
        {
            var inside = _art.Interior;
            int top = Min(inside.Top, CeilToInt(Max(_back)));
            for (int y = bottom; y <= top; y++)
            {
                var row = inside.Rows[y].Inset(style.WallInset);
                for (int x = row.Left; x <= row.Right; x++)
                {
                    int pixel = y * Width + x;
                    if (!inside.Contains(pixel) || _art.Pixels[pixel].a != 0) continue;
                    if (y <= _front[x])
                        Pixels[pixel] = y > _front[x] - 1 ? style.Highlight : style.Body;
                    else if (y <= _back[x])
                        Pixels[pixel] = y > _back[x] - 1 ? style.Crest : style.RearWave;
                }
            }
        }

        // Bubbles share the exact moving waterline and the label's occlusion mask.
        private void DrawBubbles(PotionStyleSO style, int bottom, int fill, float time, int slot, float slosh)
        {
            const float SlotOffset = .31f, FadeTime = .12f;
            for (int bubble = 0; bubble < style.BubbleCount; bubble++)
            {
                float stagger = (float)bubble / style.BubbleCount + slot * SlotOffset;
                float clock = time * style.CyclesPerSecond + stagger;
                float age = Repeat(clock, 1);
                float height = Lerp(style.BubbleTravel.x, style.BubbleTravel.y, age);
                int y = RoundToInt(Lerp(bottom, fill, height - slosh * .05f));
                var row = _art.Interior.Rows[y].Inset(style.WallInset);
                int size = bubble % 3 == 0 ? style.BubbleRadius * 2 : style.BubbleRadius;
                int radius = Min(size, FloorToInt(row.Radius - .5f));
                if (radius < 1) continue;

                float drift = BubblePath(bubble, FloorToInt(clock), slot, age);
                int x = RoundToInt(row.Center + (row.Radius - radius - .5f) * drift);
                float fade = Clamp01(Min(age, 1 - age) / FadeTime);
                float clearance = Clamp01((_front[x] - y - radius) / radius);
                PaintBubble(x, y, radius, style.Highlight, fade * clearance);
            }
        }

        // Alternate sides and periodically cross behind the paper. Perlin noise is deterministic
        // so animation never consumes the run's random stream.
        private static float BubblePath(int bubble, int cycle, int slot, float age)
        {
            float side = bubble % 2 == 0 ? -1 : 1;
            float wobble = .1f * (PerlinNoise(bubble + age, cycle + slot) - .5f);
            bool crosses = (bubble + cycle + slot) % 4 == 0;
            return side * (SmoothStep(.94f, crosses ? -.2f : .9f, age) + wobble);
        }

        private void PaintBubble(int centerX, int centerY, int radius, Color32 color, float opacity)
        {
            if (opacity <= 0) return;
            for (int y = Max(0, centerY - radius); y <= Min(Height - 1, centerY + radius); y++)
            for (int x = Max(0, centerX - radius); x <= Min(Width - 1, centerX + radius); x++)
            {
                int pixel = y * Width + x;
                if (_art.Pixels[pixel].a != 0 || Pixels[pixel].a == 0 || y >= _front[x] - 1) continue;
                int dx = x - centerX, dy = y - centerY;
                if (dx * dx + dy * dy <= radius * (radius + 1))
                    Pixels[pixel] = Color32.Lerp(Pixels[pixel], color, opacity);
            }
        }
    }
}
