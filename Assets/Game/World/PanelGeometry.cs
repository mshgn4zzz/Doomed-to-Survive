using System;
using UnityEngine;

namespace Landing.World
{
    public class PanelGeometry : IDisposable
    {
        public const float Width = 3.02f;
        public const float Height = 3.16f;
        public const float Depth = .265f;
        private readonly Vector3[] _vertices = new Vector3[24];
        private readonly Vector2[] _corners = new Vector2[24];
        private readonly int[] _triangles = new int[36];
        private int _face;

        public PanelGeometry()
        {
            Vector3 horizontal = Vector3.right * Width;
            Vector3 vertical = Vector3.up * Height;
            Vector3 inward = Vector3.forward * Depth;
            Vector3 a = -(horizontal + inward) * .5f;
            Vector3 b = a + horizontal;
            Vector3 c = b + inward;
            Vector3 d = a + inward;
            AddQuad(a, horizontal, vertical, 0, 1);
            AddQuad(c, -horizontal, vertical, 0, 1);
            AddQuad(b, inward, vertical, .937f, .059f);
            AddQuad(d, -inward, vertical, .006f, .06f);
            AddQuad(a + vertical, horizontal, inward, .006f, .06f);
            AddQuad(d, horizontal, -inward, .006f, .06f);
            Mesh = new Mesh();
            Mesh.name = "Landing • two sides";
            Mesh.vertices = _vertices;
            Mesh.uv = _corners;
            Mesh.subMeshCount = 2;
            Mesh.SetTriangles(_triangles, 0, 6, 0);
            Mesh.SetTriangles(_triangles, 6, 30, 1);
            Mesh.RecalculateNormals();
            Mesh.RecalculateTangents();
            Mesh.RecalculateBounds();
            Door = Resources.Load<Material>("Paper/Wall");
            Meters = Resources.Load<Material>("Paper/Meters");
        }

        public Mesh Mesh { get; }
        public Material Door { get; }
        public Material Meters { get; }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Mesh);
        }

        private void AddQuad(Vector3 origin, Vector3 right, Vector3 up, float start, float width)
        {
            int first = _face * 4;
            _vertices[first] = origin;
            _vertices[first + 1] = origin + up;
            _vertices[first + 2] = origin + right + up;
            _vertices[first + 3] = origin + right;
            _corners[first] = new Vector2(start, 0);
            _corners[first + 1] = new Vector2(start, 1);
            _corners[first + 2] = new Vector2(start + width, 1);
            _corners[first + 3] = new Vector2(start + width, 0);
            int index = _face * 6;
            _triangles[index] = first;
            _triangles[index + 1] = first + 1;
            _triangles[index + 2] = first + 2;
            _triangles[index + 3] = first + 2;
            _triangles[index + 4] = first + 3;
            _triangles[index + 5] = first;
            _face++;
        }
    }
}
