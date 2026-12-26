using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class BearingStrip : Graphic
    {
        public const float Limit = 90;
        public const float Unit = 4.16f;
        private const float Step = 5;
        private readonly Color _dark = new Color(.016f, .036f, .053f, .92f);
        private readonly Color _light = new Color(.97f, .896f, .74f);
        private readonly Color _accent = new Color(1, .694f, .268f);
        private float _heading;

        public void Turn(float degrees)
        {
            if (Mathf.Abs(_heading - degrees) > .005f)
            {
                _heading = degrees;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            int centre = Mathf.FloorToInt(_heading / Step);
            float previous = -Limit * Unit;

            for (int i = centre - 17; i <= centre + 18; i++)
            {
                float x = (i * Step - _heading) * Unit;
                DrawLine(mesh, previous, x);
                previous = x;

                float height = 4.75f;
                float width = .77f;

                if (i % 9 == 0)
                {
                    height = 13;
                    width = 1.75f;
                }
                else if (i % 3 == 0)
                {
                    height = 9;
                    width = 1.04f;
                }

                Color shade = Fade(_dark, x);
                Color mark = Fade(_light, x);
                DrawTick(mesh, x, height, width + 1.51f, -1.5f, shade);
                DrawTick(mesh, x, height, width, 0, mark);
            }

            DrawLine(mesh, previous, Limit * Unit);
            DrawPointer(mesh, -3, 10.1f, 19, _dark);
            DrawPointer(mesh, -4, 7.3f, 13.9f, _accent);
        }

        private Color Fade(Color ink, float x)
        {
            ink.a *= Mathf.Clamp01((Limit * Unit - Mathf.Abs(x)) / 54);
            return ink;
        }

        private void DrawLine(VertexHelper mesh, float start, float stop)
        {
            if (stop - start < .01f)
            {
                return;
            }

            DrawStroke(mesh, start, stop, 1, -3.32f, _dark);
            DrawStroke(mesh, start, stop, 1, -.9f, _light);
        }

        private void DrawStroke(VertexHelper mesh, float start, float stop, float top, float bottom, Color ink)
        {
            int at = mesh.currentVertCount;
            Color left = Fade(ink, start);
            Color right = Fade(ink, stop);
            mesh.AddVert(new Vector2(start, bottom), left, Vector2.zero);
            mesh.AddVert(new Vector2(start, top), left, Vector2.zero);
            mesh.AddVert(new Vector2(stop, top), right, Vector2.zero);
            mesh.AddVert(new Vector2(stop, bottom), right, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at + 2, at + 3, at);
        }

        private void DrawTick(VertexHelper mesh, float x, float height, float half, float foot, Color ink)
        {
            int at = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x - half, foot), ink, Vector2.zero);
            mesh.AddVert(new Vector2(x - half, height), ink, Vector2.zero);
            mesh.AddVert(new Vector2(x + half, height), ink, Vector2.zero);
            mesh.AddVert(new Vector2(x + half, foot), ink, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at + 2, at + 3, at);
        }

        private void DrawPointer(VertexHelper mesh, float top, float width, float height, Color ink)
        {
            int at = mesh.currentVertCount;
            mesh.AddVert(new Vector2(-width, top - height), ink, Vector2.zero);
            mesh.AddVert(new Vector2(0, top), ink, Vector2.zero);
            mesh.AddVert(new Vector2(width, top - height), ink, Vector2.zero);
            mesh.AddVert(new Vector2(0, top - height * .78f), ink, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 3);
            mesh.AddTriangle(at + 1, at + 2, at + 3);
        }
    }
}
