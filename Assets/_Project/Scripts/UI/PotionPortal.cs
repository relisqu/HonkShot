using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Scripts.UI
{
    // Pixel coordinates follow the 960 x 540 design, with y increasing downwards.
    internal sealed class PotionPortal
    {
        public const float Cover = 1.22f, Reveal = 1.42f, End = 2.08f;
        private const int Width = 960, Height = 540;
        private Color32[] _pixels = new Color32[Width * Height];
        private int _width = Width, _height = Height;
        private readonly Texture2D _texture;
        private readonly RawImage _image;
        private readonly RectTransform _group;
        private readonly Button _reroll;
        private readonly CanvasGroup _atmosphere;
        private readonly List<Path> _paths = new();
        private readonly PotionBottle[] _bottles = { new(), new(), new() };
        private readonly Color32[] _shine = { RGB(0xffe0a8), RGB(0xfff0ff), RGB(0xdbffc4) };
        private Vector2 _lastBounds;
        private float _unit;
        private readonly Color32 _ink = RGB(0x07031b);
        private readonly Color32[] _dark = { RGB(0x872d50), RGB(0x4335a6), RGB(0x075463) };
        private readonly Color32[] _mid = { RGB(0xe95c62), RGB(0x8853ee), RGB(0x0aad95) };
        private readonly Color32[] _light = { RGB(0xff9281), RGB(0xca8aff), RGB(0x51efbc) };

        private static Color32 RGB(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        private static float Ease(float value) => SmoothStep(0, 1, value);

        private class Path
        {
            public int depth;
            public float seed, speed;
            public Color32 color;
            public Vector4[] points;
        }

        public PotionPortal(RectTransform panel, RectTransform group, Button reroll)
        {
            _group = group;
            _reroll = reroll;
            _reroll.image.color = Color.clear;
            _reroll.navigation = new Navigation { mode = Navigation.Mode.None };
            _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Potion portal" };
            _image = new GameObject("Portal", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _image.transform.SetParent(panel, false);
            _image.transform.SetAsFirstSibling();
            _image.texture = _texture;
            _image.rectTransform.anchorMin = Vector2.one * .5f;
            _image.rectTransform.anchorMax = Vector2.one * .5f;
            _image.rectTransform.sizeDelta = Vector2.zero;
            var prefab = Resources.Load<GameObject>("Prefabs/UI/PotionAtmosphere");
            var particles = UnityEngine.Object.Instantiate(prefab, panel, false);
            particles.transform.SetSiblingIndex(1);
            _atmosphere = particles.AddComponent<CanvasGroup>();
            _atmosphere.blocksRaycasts = false;
            foreach (var graphic in particles.GetComponentsInChildren<Graphic>())
                if (graphic.gameObject != particles) graphic.gameObject.AddComponent<PotionParticleGrid>();
            BuildPaths(0, 6, 19, 5.9f, .57f, 0x201656, 0x251b64);
            BuildPaths(1, 5, 11, 7.2f, .88f, 0x332985, 0x392f90);
            BuildPaths(2, 7, 2.2f, 6.5f, 1.17f, 0x584cbb, 0x7162ca);
        }

        public void Dispose() => UnityEngine.Object.Destroy(_texture);

        private void DrawReroll(float unit)
        {
            Vector2 center = _group.parent.InverseTransformPoint(_reroll.transform.position);
            int x = 480 + RoundToInt(center.x / unit), y = 270 - RoundToInt(center.y / unit);
            var rim = RGB(0x7162ca);
            var arrow = RGB(0xeee2ff);
            Box(x - 20, y - 26, 41, 53, rim);
            Box(x - 26, y - 20, 53, 41, rim);
            Box(x - 18, y - 22, 37, 45, _ink);
            Box(x - 22, y - 18, 45, 37, _ink);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(x - 10, y - side * 12 - 2, 21, 5, arrow);
                Box(x - side * 12 - 2, y - side * 6 - 4, 5, 10, arrow);
                for (int j = 0; j < 8; j++)
                    Box(x + side * (8 + j), y - side * 12 - 7 + j, 1, 15 - 2 * j, arrow);
            }
        }

        private void BuildPaths(int depth, int count, float width, float length, float speed, int a, int b)
        {
            for (int i = 0; i < count; i++)
            {
                float seed = i * 2.4f + depth * 3.13f;
                var path = new Path { depth = depth, seed = seed, speed = speed * (1 + .14f * Sin(seed)),
                    color = RGB(i % 2 == 0 ? a : b), points = new Vector4[depth == 2 ? 1280 : 730] };
                for (int j = 0; j < path.points.Length; j++)
                {
                    float u = (float)j / path.points.Length;
                    float r = 564 - 532 * (.53f * u + .47f * u * u);
                    float tail = Pow(u, 5);
                    float angle = 2 * PI * i / count + depth * 1.3f +
                        (length + .86f * Cos(seed * 4)) * (.55f * u + .3f * u * u + .15f * tail);
                    float w = 2 * width * (1 + .23f * Sin(seed * 5)) * Min(1, Min(u * 6, (1 - u) * 10))
                        * (1 - .57f * u) * (.94f + .11f * Sin(angle * 7 + seed) + .05f * Cos(angle * 19));
                    path.points[j] = new Vector4(r * Cos(angle), r * Sin(angle), w, (1 - depth) * 12 * (1 - u) + 22 * tail);
                }
                _paths.Add(path);
            }
        }

        private void Box(int x, int y, int width, int height, Color32 color)
        {
            x += (_width - Width) / 2;
            y += (_height - Height) / 2;
            int left = Max(0, x), right = Min(_width, x + width);
            if (right <= left) return;
            int end = Min(_height, y + height);
            for (int row = Max(0, y); row < end; row++)
            {
                int offset = (_height - 1 - row) * _width;
                for (int k = offset + left; k < offset + right; k++) _pixels[k] = color;
            }
        }

        private void Oval(float x, float y, float rx, float ry, Color32 color)
        {
            int h = RoundToInt(ry);
            for (int j = -h; j <= h; j++)
            {
                float v = j / (h + .5f);
                int w = RoundToInt(rx * Sqrt(1 - v * v));
                Box(RoundToInt(x) - w, RoundToInt(y) + j, 2 * w + 1, 1, color);
            }
        }

        private void Star(float x, float y, int r, Color32 color)
        {
            int px = RoundToInt(x), py = RoundToInt(y);
            Box(px - r, py, 2 * r + 1, 1, color);
            Box(px, py - r, 1, 2 * r + 1, color);
        }

        // The depth order matters here. Stars and far dust disappear under
        // the spiral, rim smoke sits over it, and only the UI motes cross glass.
        private static float Rim(float x)
        {
            float dx = (x - 480) / 526;
            return 452 - 182 * Sqrt(Max(0, 1 - dx * dx));
        }

        private void Sky(float t, float fade)
        {
            var sky = RGB(0x10042d);
            for (int i = 0; i < 86; i++)
            {
                float x = i * 346 % Width;
                float age = Repeat(i * .618034f + t * (.055f + .012f * Cos(i)), 1);
                float rim = Rim(x);
                float y = rim + 30 - (rim - 50) * age * age;
                float pulse = Sin(i * 17 + t * 2.2f);
                Color32 color = RGB(age > .91f || age < .05f ? 0x38296e : pulse > .8f ? 0xad9afa : 0x6552af);
                int px = RoundToInt(x + 6 * Sin(i + t));
                int py = RoundToInt(y);
                int arm = pulse > .92f ? 2 : 0;
                color = Color32.Lerp(color, sky, fade);
                Box(px - arm, py, 2 + 2 * arm, 2, color);
                if (arm > 0) Box(px, py - arm, 2, 2 + 2 * arm, color);
            }
            for (int i = 0; i < 46; i++)
            {
                float age = Repeat(i * .618034f + t * (.023f + .006f * Sin(i)), 1);
                float x = (i * 358 + 62) % Width + 8 * Sin(i + t * .4f);
                float r = (1 + i % 2) * (1 - .78f * age) * 2;
                Oval(x, 548 - 560 * age, r, r, Color32.Lerp(RGB(i % 4 == 0 ? 0x382b79 : 0x211650), sky, fade));
            }
        }

        private void RimSmoke(float t, float fade)
        {
            for (int i = 0; i < 52; i++)
            {
                float age = Repeat(i * .618034f + t * (.105f + .038f * Sin(i)), 1);
                float x = (i * 274 + 38) % Width + 12 * Sin(i + t * .95f);
                float y = Rim(x) + 24 - age * (116 + 72 * Cos(i * 7));
                float r = 2 * (2 + i % 4) * Min(1, age * 8) * (1 - age) * (1 - fade);
                if (r >= 1) Oval(x, y, r, r, RGB(age > .58f ? 0x1b1048 : i % 4 == 0 ? 0x362c88 : 0x251c65));
            }
        }

        private void Flow(float time, float cy, float aspect, float hole, float scale, bool reveal)
        {
            foreach (var path in _paths)
            {
                float angle = -time * (.095f + .022f * Cos(path.seed)) + .035f * Sin(time * .72f + path.seed);
                float c = Cos(angle), s = Sin(angle);
                float offset = reveal ? scale * 619.28f : hole - .96f * Min(hole, 32) * scale;
                float phase = path.seed - path.speed * time;
                float step = 2 * PI * 1.38f / path.points.Length;
                foreach (var p in path.points)
                {
                    float factor = hole == 0 ? scale : scale + offset / Sqrt(p.x * p.x + p.y * p.y);
                    float x = 480 + (p.x * c - p.y * s) * factor;
                    float y = cy + p.w * scale + (p.x * s + p.y * c) * factor * (reveal ? 1 : aspect + .019f * path.depth);
                    float crest = Cos(phase);
                    phase += step;
                    float size = p.z * scale * (path.depth == 0 ? .84f + .22f * crest :
                        path.depth == 1 ? .72f + .52f * crest : Min(1, .66f + 1.1f * crest));
                    // V24's smallest brush was 2 x 1 on a half-resolution canvas.
                    // Preserve its footprint while still moving in native pixel steps.
                    if (size < .9f || y > 600 || x < -88 || x > 1048) continue;
                    int h = Max(2, RoundToInt(size * .72f));
                    Box(RoundToInt(x - size), RoundToInt(y - h * .5f), Max(4, RoundToInt(2 * size)), h, path.color);
                }
            }
        }

        private void DrawBottle(PotionBottle bottle, float x, float y, float scale)
        {
            int width = RoundToInt(PotionBottle.Width * scale);
            int height = RoundToInt(PotionBottle.Height * scale);
            int left = RoundToInt(x) - width / 2 + (_width - Width) / 2;
            int bottom = _height - RoundToInt(y) - (_height - Height) / 2;
            for (int row = 0; row < height; row++)
            {
                if ((uint)(bottom + row) >= _height) continue;
                int src = (2 * row + 1) * PotionBottle.Height / (2 * height) * PotionBottle.Width;
                int dst = (bottom + row) * _width + left;
                if (scale == 1 && left >= 0 && left + width <= _width)
                {
                    for (int col = 0; col < width; col++)
                    {
                        var pixel = bottle.Pixels[src + col];
                        if (pixel.a != 0) _pixels[dst + col] = pixel;
                    }
                    continue;
                }
                for (int col = Max(0, -left); col < width && left + col < _width; col++)
                {
                    var pixel = bottle.Pixels[src + (2 * col + 1) * PotionBottle.Width / (2 * width)];
                    if (pixel.a != 0) _pixels[dst + col] = pixel;
                }
            }
        }

        private void FitPanel(Vector2 bounds)
        {
            _lastBounds = bounds;
            // Only the outer 30 pixels on either side may be cropped on taller screens.
            // Fit in canvas units so CanvasScaler handles physical resolution exactly once.
            _unit = Min(bounds.x / (Width - 60), bounds.y / Height);
            int width = 2 * CeilToInt(bounds.x / (2 * _unit) - .0001f);
            int height = 2 * CeilToInt(bounds.y / (2 * _unit) - .0001f);
            _image.rectTransform.sizeDelta = new Vector2(width, height) * _unit;
            _atmosphere.transform.localScale = Vector3.one * (_unit / 2);
            _group.localScale = Vector3.one * _unit;
            if (_width != width || _height != height)
            {
                _width = width;
                _height = height;
                _texture.Reinitialize(width, height);
                _pixels = new Color32[width * height];
            }
        }

        public void Render(ItemSelectionSlotUI[] slots, int pick, float time, float elapsed, float dt)
        {
            var bounds = ((RectTransform)_group.parent).rect.size;
            if (bounds.x <= 0 || bounds.y <= 0) return;
            if (bounds != _lastBounds) FitPanel(bounds);
            float fade = Ease(elapsed / .48f);
            _atmosphere.alpha = 1 - fade;
            bool reveal = elapsed >= Reveal;
            float exit = Ease((elapsed - Reveal) / (End - Reveal));
            float rise = reveal ? 1 - exit : Ease((elapsed - .14f) / .94f);
            float cy = 448 - 178 * rise - 38 * exit;
            float aspect = .335f + .665f * rise;
            float scale = reveal ? (1 - exit) * (1 - exit) : 1 + .46f * rise;
            float radius = Max(650, .56f * Sqrt(_width * _width + _height * _height));
            float hole = radius * (reveal ? scale : Ease((elapsed - .45f) / .77f));
            bool covered = elapsed >= Cover && !reveal;
            Array.Fill(_pixels, covered ? _ink : reveal ? default : RGB(0x10042d));
            if (!covered)
            {
                if (fade < 1) Sky(time, fade);
                if (hole > 0) Oval(480, cy, hole, hole * (reveal ? 1 : aspect), _ink);
                Flow(time + 5 * Pow(Clamp(elapsed, 0, Cover), 3), cy, aspect, hole, scale, reveal);
                if (fade < 1) RimSmoke(time, fade);
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].gameObject.activeSelf) continue;
                bool main = i == pick;
                var bottle = _bottles[i];
                bottle.Prepare(slots[i]);
                float focus = bottle.Advance(main, dt);
                float u = main ? Ease((elapsed - .24f) / .53f) : Ease((elapsed - .02f) / .49f);
                float home = 236 + 244 * i;
                float x = Lerp(home, 480, u);
                float lift = main ? 28 * Sin(PI * Clamp01(elapsed / .46f)) : 0;
                float y = Round(cy + 24 * u - lift + (1 - u) * (-12 - 18 * focus + 3 * Sin(1.65f * time + i * 2)));
                slots[i].PositionHitArea(home);
                if (u >= 1) continue;
                if (elapsed < 0)
                {
                    Oval(x, 448, 105 - 22 * focus, 24 - 7 * focus, _ink);
                    if (main)
                    {
                        for (int n = 0; n < 10; n++)
                            Box((int)x - 10 + n, (int)y - 305 + n + RoundToInt(2 * Sin(time * 4)), 21 - n * 2, 1, _light[i]);
                        for (int n = 0; n < 6; n++)
                        {
                            Star(x + (n % 2 == 0 ? -1 : 1) * (88 + 15 * Sin(n * 7)), y - 128 - n * 26,
                                RoundToInt(focus * (4 + 2 * Sin(time * 4 + n))), _light[i]);
                        }
                    }
                }
                bottle.Paint(i, time, _dark[i], _mid[i], _light[i], _shine[i]);
                DrawBottle(bottle, x, y, 1 - u);
            }
            if (elapsed >= 0 && elapsed < .82f)
            {
                for (int i = 0; i < 40; i++)
                {
                    float u = Ease((elapsed - .013f * (i % 15)) / .62f);
                    if (u <= 0 || u >= 1) continue;
                    float angle = i * 2.4f + u * 2.2f;
                    float r = (168 + i % 9 * 48) * (1 - u);
                    Star(480 + r * Cos(angle), cy + aspect * r * Sin(angle), i % 4 == 0 ? 1 : 0,
                        i % 5 == 0 ? _light[pick] : RGB(0x9584ea));
                }
            }
            if (_reroll.gameObject.activeInHierarchy) DrawReroll(_unit);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _image.color = new Color(1, 1, 1, 1 - Ease((exit - .32f) / .66f));
        }
    }
}
