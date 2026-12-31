using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class GesturePage : IDisposable
    {
        private const int GripCount = (int)GripDrawing.Rest + 1;
        private const float Extent = 256;
        private readonly Texture2D _page;
        private readonly List<Sprite> _art = new List<Sprite>();
        private readonly Sprite[] _front = new Sprite[GripCount];
        private readonly Sprite[] _rear = new Sprite[GripCount];
        private readonly Vector2[] _base = new Vector2[GripCount];

        public GesturePage(Material paint = null)
        {
            _page = Resources.Load<Texture2D>("Paper/MilaGestures");
            if (_page == null)
            {
                throw new MissingReferenceException("Missing Mila gesture atlas.");
            }

            if (paint != null)
            {
                Strokes = new Material(paint);
                Strokes.EnableKeyword("MILA_HAND_INK");
            }

            Canvas = Cut("Gesture", 0, 0, 248, 248, 124, 124);
            Add(GripDrawing.Fist, 1, 0, 22, 5);
            Add(GripDrawing.Cradle, 3, 0, 20, 5);
            Add(GripDrawing.Trace, 0, 1, 39, 9);
            Add(GripDrawing.Spread, 1, 1, 21, 3);
            Add(GripDrawing.Pinch, 3, 1, 25, 5);
            Add(GripDrawing.Brush, 0, 2, 20, 3);
            Add(GripDrawing.Trigger, 1, 2, 23, 5);
            Add(GripDrawing.Loose, 2, 0, 20, 5);
            Add(GripDrawing.Dose, 3, 3, 33, 5);
            Add(GripDrawing.Rest, 2, 3, 18.976f, 4.034f);
            _rear[(int)GripDrawing.Fist] = GetCell("Fingers about grip", 0, 0);
            _rear[(int)GripDrawing.Trigger] = _rear[(int)GripDrawing.Fist];
            _rear[(int)GripDrawing.Pinch] = GetCell("Opposed thumb", 2, 1);
            _rear[(int)GripDrawing.Cradle] = _front[(int)GripDrawing.Loose];
        }

        public Sprite Canvas { get; }
        public Material Strokes { get; }

        public Sprite GetFront(GripDrawing grip)
        {
            return _front[(int)grip];
        }

        public Sprite GetRear(GripDrawing grip)
        {
            return _rear[(int)grip];
        }

        public Vector2 GetSocket(GripDrawing grip)
        {
            return _base[(int)grip];
        }

        public void Dispose()
        {
            foreach (Sprite drawing in _art)
            {
                UnityEngine.Object.Destroy(drawing);
            }

            _art.Clear();
            if (Strokes != null)
            {
                UnityEngine.Object.Destroy(Strokes);
            }
        }

        private void Add(GripDrawing grip, int column, int row, float x, float y)
        {
            _front[(int)grip] = GetCell(grip.ToString(), column, row);
            _base[(int)grip] = new Vector2(-x, -y);
        }

        private Sprite GetCell(string name, int column, int row)
        {
            int middle = 32 + column * 64;
            int height = 58 + 44 * row;
            int anchor = middle;

            if (row == 1 && column == 0)
            {
                anchor = 48;
            }
            else if (row == 1 && column == 1)
            {
                anchor = 95;
            }

            if (row == 3 && column == 3)
            {
                anchor = 232;
            }

            if (row == 2)
            {
                height = 147;
            }

            return Cut(name, middle - 32, height - 20, 64, 42, anchor, height);
        }

        private Sprite Cut(string name, float x, float y, float width, float height, float px, float py)
        {
            float ratio = _page.width / Extent;
            var pivot = new Vector2((px - x) / width, 1 - (py - y) / height);
            var rect = new Rect(x * ratio, (Extent - y - height) * ratio, width * ratio, height * ratio);
            Sprite drawing = Sprite.Create(_page, rect, pivot, 500 * ratio, 0, SpriteMeshType.FullRect);
            drawing.name = name;
            _art.Add(drawing);
            return drawing;
        }
    }
}
