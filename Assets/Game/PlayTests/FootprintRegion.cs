#if UNITY_EDITOR
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class FootprintRegion
    {
        private readonly int _size;
        private readonly int[] _queue;
        private readonly int[] _regions;
        private int _body;
        private int _end;

        public FootprintRegion(int size)
        {
            _size = size;
            _queue = new int[size * size];
            _regions = new int[size * size];
        }

        public int AttachedCount { get; private set; }

        public int MeasureIslands(Color32[] pixels)
        {
            Color32 sky = pixels[0];
            for (int i = 0; i < pixels.Length; i++)
            {
                _regions[i] = 0;
                if (Mathf.Abs(pixels[i].r - sky.r) > 31 || Mathf.Abs(pixels[i].b - sky.b) > 31)
                {
                    _regions[i] = -1;
                }
            }

            _body = 0;
            int count = 0;
            int largest = 0;
            int region = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (_regions[i] != -1)
                {
                    continue;
                }

                _end = 0;
                region++;
                Append(i, region);
                for (int current = 0; current < _end; current++)
                {
                    int point = _queue[current];
                    int x = point % _size;
                    for (int line = point - _size; line <= point + _size; line += _size)
                    {
                        if (line < 0 || line >= pixels.Length)
                        {
                            continue;
                        }

                        if (x != 0)
                        {
                            Append(line - 1, region);
                        }

                        Append(line, region);
                        if (x < _size - 1)
                        {
                            Append(line + 1, region);
                        }
                    }
                }

                if (_end > largest)
                {
                    _body = region;
                    largest = _end;
                }

                count += _end;
            }

            AttachedCount = largest;
            return count - largest;
        }

        public int CountSole(Camera camera, Vector3 origin, Vector3 heading, Vector4 ankle)
        {
            Vector3 sole = Vector3.up * (ankle.y - .03f * Mathf.Cos(ankle.w));
            sole += heading * (ankle.z - .03f * Mathf.Sin(ankle.w));
            sole -= Vector3.Cross(Vector3.up, heading) * ankle.x;
            return CountAttached(camera, origin + 1.77f * sole);
        }

        public int CountAttached(Camera camera, Vector3 position)
        {
            Vector3 viewport = camera.WorldToViewportPoint(position);
            int x = Mathf.FloorToInt(viewport.x * _size);
            int y = Mathf.FloorToInt(viewport.y * _size);
            int count = 0;
            for (int row = y - 2; row <= y + 2; row++)
            {
                for (int column = x - 2; column <= x + 2; column++)
                {
                    if (row >= 0 && row < _size && column >= 0 && column < _size &&
                        _body > 0 && _regions[row * _size + column] == _body)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public int CountHoles(Camera camera, Vector3 centre, Vector2 extent)
        {
            Vector3 axis = camera.transform.right * extent.x + Vector3.up * extent.y;
            Vector3 start = camera.WorldToViewportPoint(centre - axis);
            Vector3 end = camera.WorldToViewportPoint(centre + axis);
            int minX = Mathf.Max(0, Mathf.CeilToInt(start.x * _size));
            int maxX = Mathf.Min(_size, Mathf.FloorToInt(end.x * _size));
            int minY = Mathf.Max(0, Mathf.CeilToInt(start.y * _size));
            int maxY = Mathf.Min(_size, Mathf.FloorToInt(end.y * _size));
            int count = 0;
            for (int y = minY; y < maxY; y++)
            {
                for (int x = minX; x < maxX; x++)
                {
                    if (_regions[y * _size + x] == 0)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private void Append(int index, int body)
        {
            if (_regions[index] == -1)
            {
                _regions[index] = body;
                _queue[_end++] = index;
            }
        }
    }
}
#endif
