using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public sealed class PotionParticleGrid : MonoBehaviour, IMeshModifier
    {
        public const float UnitsPerPixel = 2;
        private readonly List<Vector3> _vertices = new();

        internal static void AttachToRenderers(Transform particleLayer)
        {
            // Coffee creates its renderer children when the particle layer is enabled.
            foreach (Transform child in particleLayer)
            {
                if (!child.TryGetComponent<Graphic>(out _)) continue;
                if (!child.TryGetComponent<PotionParticleGrid>(out _))
                    child.gameObject.AddComponent<PotionParticleGrid>();
            }
        }

        public void ModifyMesh(Mesh mesh)
        {
            mesh.GetVertices(_vertices);
            for (int i = 0; i < _vertices.Count; i++)
            {
                Vector3 point = _vertices[i];
                point.x = Snap(point.x);
                point.y = Snap(point.y);
                _vertices[i] = point;
            }
            mesh.SetVertices(_vertices);
        }

        private static float Snap(float value) => Mathf.Round(value / UnitsPerPixel) * UnitsPerPixel;
        public void ModifyMesh(VertexHelper vertices) { }
    }
}
