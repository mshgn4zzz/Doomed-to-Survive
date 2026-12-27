using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FoldingPaper : Graphic
    {
        private const float Distance = 1870;
        private const int Columns = 9;
        private const int Rows = 10;
        private const float RestAngle = 3.2f;
        private Texture _texture;
        private Mesh _depth;
        private float _left;
        private float _right;
        private float _crease;

        public override Texture mainTexture => _texture;
        public float LeftGrip { get; private set; }
        public float RightGrip { get; private set; }

        public void SetPaper(Texture texture, Material surface, Mesh depth = null)
        {
            _depth = depth;
            _texture = texture;
            material = surface;
            raycastTarget = false;
            SetAllDirty();
        }

        public void Spread(float progress)
        {
            float first = Mathf.SmoothStep(172, RestAngle, Mathf.InverseLerp(.21f, .83f, progress));
            float last = Mathf.SmoothStep(175, RestAngle, Mathf.InverseLerp(.28f, .94f, progress));
            float crease = Mathf.SmoothStep(47, 2.8f, Mathf.InverseLerp(.08f, .58f, progress));

            if (first == _left && last == _right && crease == _crease)
            {
                return;
            }

            _left = first;
            _right = last;
            _crease = crease;
            float width = rectTransform.rect.width;
            LeftGrip = LocateEdge(width, _left);
            RightGrip = LocateEdge(width, _right);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            DrawPanel(mesh, -1, _left);
            DrawPanel(mesh, 1, _right);
            DrawPanel(mesh, 0, 0);

            if (_depth != null)
            {
                mesh.FillMesh(_depth);
                _depth.RecalculateBounds();
            }
        }

        private float LocateEdge(float width, float angle)
        {
            float wing = width / 3;
            float projected = wing * Mathf.Max(0, Mathf.Cos(angle * Mathf.Deg2Rad));
            float depth = wing * Mathf.Sin(angle * Mathf.Deg2Rad);
            return Mathf.Max(wing * .5f, (wing * .5f + projected) * Distance / (Distance + depth));
        }

        private void DrawPanel(VertexHelper mesh, int sector, float degrees)
        {
            float horizon = Mathf.Cos(degrees * Mathf.Deg2Rad);
            float fold = Mathf.Sin(degrees * Mathf.Deg2Rad);
            float angle = _crease * Mathf.Deg2Rad;
            float arc = Mathf.Sin(angle);
            float vertical = Mathf.Cos(angle);
            float width = rectTransform.rect.width / 3;
            float height = rectTransform.rect.height;
            int first = mesh.currentVertCount;

            for (int row = 0; row <= Rows; row++)
            {
                float v = row / (float)Rows;
                float y = height * (v - .5f);
                float spine = Mathf.Abs(y) * arc;

                for (int column = 0; column <= Columns; column++)
                {
                    float u = column / (float)Columns;
                    float wing = u * width;
                    float offset = wing - width * .5f;
                    float depth = spine;
                    float tint = .974f - Mathf.Abs(y) * .000071f;

                    if (sector != 0)
                    {
                        offset = sector * (width * .5f + wing * horizon);
                        depth += wing * fold;
                        tint -= (sector + 1.87f) * .12f * fold;
                    }

                    float buckle = Mathf.Sin(Mathf.PI * u);
                    depth += buckle * (2.42f + fold * 14);
                    tint += buckle * .024f;
                    float perspective = Distance / (Distance + depth);
                    float ripple = buckle * (v - .6f) * (2.7f + 1.42f * sector);
                    var point = new Vector2(offset, y * vertical + ripple);
                    point *= perspective;
                    float across = (u + 1) / 3;

                    if (sector != 0)
                    {
                        across = .5f + sector * (.5f + u) / 3;
                    }

                    var shade = new Color(tint, tint, tint, 1);
                    UIVertex corner = UIVertex.simpleVert;
                    corner.position = point;
                    corner.color = shade;
                    corner.uv0 = new Vector2(across, v);
                    corner.uv1 = point;
                    mesh.AddVert(corner);

                    if (column > 0 && row > 0)
                    {
                        int end = first + row * (Columns + 1) + column;
                        int start = end - Columns - 2;
                        mesh.AddTriangle(start, end - 1, end);
                        mesh.AddTriangle(start, end, start + 1);
                    }
                }
            }
        }
    }
}
