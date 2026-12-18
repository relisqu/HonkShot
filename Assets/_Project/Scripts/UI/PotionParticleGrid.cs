using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    // Coffee supplies animated quads. Round each into pixel rows with a faint
    // outer halo. Two prefab units map to a single pixel of the potion artwork.
    public sealed class PotionParticleGrid : MonoBehaviour, IMeshModifier
    {
        private readonly List<Vector3> _quads = new();
        private readonly List<Color32> _tints = new();
        private readonly List<Vector3> _vertices = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();

        public void ModifyMesh(Mesh mesh)
        {
            mesh.GetVertices(_quads);
            mesh.GetColors(_tints);
            _vertices.Clear();
            _colors.Clear();
            _indices.Clear();
            for (int i = 0; i + 3 < _quads.Count; i += 4)
            {
                Vector3 center = (_quads[i] + _quads[i + 2]) * .5f;
                int x = Mathf.RoundToInt(center.x / 2 + 16 * Mathf.Sin(Time.unscaledTime * .76f + center.y * .006f));
                int y = Mathf.RoundToInt(center.y / 2);
                int r = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(_quads[i], _quads[i + 1]) / 4));
                var tint = _tints[i];
                Disc(x, y, r + 2, new Color32(133, 115, 236, (byte)(tint.a * .42f)));
                Disc(x, y, r, tint);
            }
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_indices, 0);
        }

        private void Disc(int x, int y, int r, Color32 color)
        {
            for (int j = -r; j <= r; j++)
            {
                int w = Mathf.RoundToInt(Mathf.Sqrt(r * r - j * j));
                int left = (x - w) * 2, right = (x + w + 1) * 2, bottom = (y + j) * 2;
                int start = _vertices.Count;
                _vertices.Add(new Vector3(left, bottom + 2));
                _vertices.Add(new Vector3(right, bottom + 2));
                _vertices.Add(new Vector3(right, bottom));
                _vertices.Add(new Vector3(left, bottom));
                for (int k = 0; k < 4; k++) _colors.Add(color);
                _indices.Add(start);
                _indices.Add(start + 1);
                _indices.Add(start + 2);
                _indices.Add(start);
                _indices.Add(start + 2);
                _indices.Add(start + 3);
            }
        }

        public void ModifyMesh(VertexHelper vertices) { }
    }
}
