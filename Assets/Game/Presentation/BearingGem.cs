using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class BearingGem : Graphic
    {
        private readonly Color _shadow = new Color(.105f, .039f, .05f, .98f);
        private readonly Color _border = new Color(1, .579f, .457f);
        private readonly Color _red = new Color(.91f, .068f, .039f);
        private readonly Color _gold = new Color(1, .57f, .079f);
        private bool _isAttacking;

        public void Alert(bool isAttacking)
        {
            if (_isAttacking != isAttacking)
            {
                _isAttacking = isAttacking;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();

            if (_isAttacking)
            {
                DrawDiamond(mesh, 0, 12, 14, _shadow);
                DrawDiamond(mesh, 0, 10.1f, 12, _gold);
                DrawDiamond(mesh, 0, 8, 10.3f, _red);
                DrawDiamond(mesh, 2.4f, 2, 4.7f, Color.white);
                DrawDiamond(mesh, -4.7f, 1.8f, 1.8f, Color.white);
                return;
            }

            DrawDiamond(mesh, 0, 10, 11.9f, _shadow);
            DrawDiamond(mesh, 0, 8, 9.9f, _border);
            DrawDiamond(mesh, 0, 6.24f, 7.73f, _red);
        }

        private void DrawDiamond(VertexHelper mesh, float centre, float width, float height, Color ink)
        {
            int at = mesh.currentVertCount;
            mesh.AddVert(new Vector2(-width, centre), ink, Vector2.zero);
            mesh.AddVert(new Vector2(0, centre + height), ink, Vector2.zero);
            mesh.AddVert(new Vector2(width, centre), ink, Vector2.zero);
            mesh.AddVert(new Vector2(0, centre - height), ink, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at + 2, at + 3, at);
        }
    }
}
