using UnityEngine;

namespace Landing.World
{
    public class ReliefSheet
    {
        private const int Columns = 96;
        private const int TotalRows = 192;
        private const int LowerLegRows = 48;
        private const int FullLegRows = 68;
        private const int ArmRows = 33;
        private const int LimbColumns = Columns / 2;
        private const int LegLayer = 1;
        private const int ArmLayer = 2;
        private const int StandingTorsoBottom = 33;
        private const int StandingTorsoTop = 127;
        private const int StandingTorsoShift = -2;
        private const int LowerLegTop = 31;
        private const int LowerLegShift = 2;
        private const int CrouchingTorsoBottom = 46;
        private const int CrouchingTorsoTop = 105;
        private const int CrouchingTorsoShift = -12;
        private const int FullLegTop = 45;
        private const int FullLegShift = 7;
        private const int ArmBottom = 106;
        private const int ArmTop = 128;
        private const int ArmShift = -62;
        private const float Unit = 1f / 128;
        private readonly bool _isCrouching;
        private readonly Vector3[] _points;
        private readonly Vector2[] _coordinates;
        private readonly int[] _indices;
        private int _vertex;
        private int _index;

        public ReliefSheet(bool isCrouching)
        {
            _isCrouching = isCrouching;
            int vertices = CountBody(TotalRows - LowerLegRows) + CountPair(LowerLegRows);

            if (_isCrouching)
            {
                vertices = CountBody(TotalRows - FullLegRows - ArmRows) + CountPair(FullLegRows) + CountPair(ArmRows);
            }

            _points = new Vector3[vertices];
            _coordinates = new Vector2[vertices];
            _indices = new int[Columns * TotalRows * 6];
        }

        public Mesh Create()
        {
            _vertex = 0;
            _index = 0;
            string sheetName = "Mila / three relief layers";

            if (_isCrouching)
            {
                sheetName = "Mila / five relief layers";
                int rows = TotalRows - FullLegRows - ArmRows;
                AddBody(rows, CrouchingTorsoBottom, CrouchingTorsoTop, CrouchingTorsoShift);
                AddPair(LegLayer, FullLegRows, 0, FullLegTop, FullLegShift);
                AddPair(ArmLayer, ArmRows, ArmBottom, ArmTop, ArmShift);
            }
            else
            {
                int rows = TotalRows - LowerLegRows;
                AddBody(rows, StandingTorsoBottom, StandingTorsoTop, StandingTorsoShift);
                AddPair(LegLayer, LowerLegRows, 0, LowerLegTop, LowerLegShift);
            }

            var sheet = new Mesh
            {
                name = sheetName,
                vertices = _points,
                uv = _coordinates,
                triangles = _indices,
                bounds = new Bounds(Vector3.up, new Vector3(1.7f, 2.6f, 1.7f))
            };

            sheet.UploadMeshData(true);
            return sheet;
        }

        private int CountBody(int rows)
        {
            return (Columns + 1) * (rows + 1);
        }

        private int CountPair(int rows)
        {
            return 2 * (LimbColumns + 1) * (rows + 1);
        }

        private void AddBody(int rows, int bottom, int top, int shift)
        {
            AddLayer(0, Columns, rows, Rect.MinMaxRect(0, bottom * Unit, 1, top * Unit), shift * Unit);
        }

        private void AddPair(int layer, int rows, int bottom, int top, int shift)
        {
            Rect left = Rect.MinMaxRect(0, bottom * Unit, .5f, top * Unit);
            Rect right = Rect.MinMaxRect(.5f, bottom * Unit, 1, top * Unit);
            AddLayer(-layer, LimbColumns, rows, left, shift * Unit);
            AddLayer(layer, LimbColumns, rows, right, shift * Unit);
        }

        private void AddLayer(int side, int columns, int rows, Rect region, float shift)
        {
            for (int row = 0; row <= rows; row++)
            {
                float v = Mathf.Lerp(region.yMin, region.yMax, row / (float)rows);

                for (int column = 0; column <= columns; column++)
                {
                    float u = Mathf.Lerp(region.xMin, region.xMax, column / (float)columns);
                    _points[_vertex] = new Vector3(u - region.center.x, v + shift, side);
                    _coordinates[_vertex] = new Vector2(u, v);

                    if (column < columns && row < rows)
                    {
                        AddCell(_vertex, _vertex + columns + 1);
                    }

                    _vertex++;
                }
            }
        }

        private void AddCell(int start, int above)
        {
            _indices[_index++] = start;
            _indices[_index++] = above;
            _indices[_index++] = start + 1;
            _indices[_index++] = start + 1;
            _indices[_index++] = above;
            _indices[_index++] = above + 1;
        }
    }
}
