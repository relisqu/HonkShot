using UnityEngine;

namespace Scripts.UI
{
    // Built once per glass sprite, before the label or item icon is stamped.
    internal sealed class GlassInterior
    {
        public readonly struct Row
        {
            public int Left { get; }
            public int Right { get; }
            public float Center => (Left + Right) * .5f;
            public float Radius => (Right - Left + 1) * .5f;

            public Row(int left, int right)
            {
                Left = left;
                Right = right;
            }

            public Row Inset(int pixels) => new(Left + pixels, Right - pixels);
        }

        private readonly int[] _regions;
        private readonly int _interior;
        public Row[] Rows { get; }
        public int Bottom { get; }
        public int Top { get; }
        public bool Contains(int index) => _interior != 0 && _regions[index] == _interior;

        public GlassInterior(Color32[] glass, int width, int height)
        {
            _regions = new int[glass.Length];
            Rows = new Row[height];
            _interior = FindLargestCavity(glass, width, height);
            Bottom = height;
            Top = -1;
            if (_interior == 0) return;

            for (int y = 0; y < height; y++)
            {
                int start = y * width, left = 0, right = width - 1;
                while (left < width && !Contains(start + left)) left++;
                while (right >= left && !Contains(start + right)) right--;
                Rows[y] = new Row(left, right);
                if (left > right) continue;
                Bottom = Mathf.Min(Bottom, y);
                Top = y;
            }
        }

        // Four neighbours keep diagonal pixel outlines sealed. Reject the exterior
        // even when it reaches between the walls of a concave bottle.
        private int FindLargestCavity(Color32[] glass, int width, int height)
        {
            var queue = new int[glass.Length];
            int region = 0, largest = 0, best = 0, count = 0;
            void Visit(int index)
            {
                if (_regions[index] != 0 || glass[index].a != 0) return;
                _regions[index] = region;
                queue[count++] = index;
            }

            for (int seed = 0; seed < glass.Length; seed++)
            {
                if (_regions[seed] != 0 || glass[seed].a != 0) continue;
                region++;
                count = 0;
                Visit(seed);
                bool outside = false;
                for (int i = 0; i < count; i++)
                {
                    int index = queue[i], x = index % width, y = index / width;
                    if (x == 0 || x == width - 1 || y == 0 || y == height - 1) outside = true;
                    if (x > 0) Visit(index - 1);
                    if (x + 1 < width) Visit(index + 1);
                    if (y > 0) Visit(index - width);
                    if (y + 1 < height) Visit(index + width);
                }
                if (outside || count <= largest) continue;
                largest = count;
                best = region;
            }
            return best;
        }
    }
}
