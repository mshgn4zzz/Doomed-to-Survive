using UnityEngine;

namespace Landing.World
{
    public class InkGrid
    {
        private readonly int _columns;
        private readonly int _rows;
        private readonly Vector2[] _points;
        private readonly ushort[] _triangles;

        public InkGrid(int columns, int rows)
        {
            _columns = columns;
            _rows = rows;
            _points = new Vector2[(rows + 1) * (columns + 1)];
            _triangles = new ushort[rows * columns * 6];
            int at = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    int i = row * (columns + 1) + col;
                    _triangles[at++] = (ushort)i;
                    _triangles[at++] = (ushort)(i + columns + 1);
                    _triangles[at++] = (ushort)(i + 1);
                    _triangles[at++] = (ushort)(i + 1);
                    _triangles[at++] = (ushort)(i + columns + 1);
                    _triangles[at++] = (ushort)(i + columns + 2);
                }
            }
        }

        public void Apply(Sprite frame)
        {
            Vector2 size = frame.rect.size;
            for (int row = 0; row <= _rows; row++)
            {
                for (int col = 0; col <= _columns; col++)
                {
                    int index = row * (_columns + 1) + col;
                    _points[index] = new Vector2(size.x * col / _columns, size.y * row / _rows);
                }
            }

            frame.OverrideGeometry(_points, _triangles);
        }
    }
}
