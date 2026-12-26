using System;
using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class Surveyor
    {
        private const float Storey = 3.07f;
        private const float Stride = .46f;
        private const float HeightMargin = .62f;
        private const int Scale = ChartPage.CellsPerMetre;
        private const int Radius = 52;
        private const int Width = 2 * Radius + 1;
        private const int Centre = Width * Radius + Radius;
        private readonly PlayerMotor _motor;
        private readonly ChartBook _book;
        private readonly SurveyTile[] _sample = new SurveyTile[Width * Width];
        private readonly bool[] _seen = new bool[Width * Width];
        private readonly LandmarkIndex _places = new LandmarkIndex();
        private Collider[] _nearby = new Collider[96];
        private ChartPage _page;
        private Vector3 _last;
        private int _east;
        private int _north;

        public Surveyor(PlayerMotor motor, ChartBook book)
        {
            _motor = motor;
            _book = book;
        }

        public void Explore()
        {
            Vector3 here = _motor.Position;

            if (_motor.IsGrounded == false || (_page != null && (here - _last).sqrMagnitude < Stride * Stride))
            {
                return;
            }

            int level = Mathf.FloorToInt((here.y + HeightMargin) / Storey);
            bool isConnected = _page != null && _page.Level == level;
            _last = here;
            _east = Mathf.FloorToInt(here.x * Scale);
            _north = Mathf.FloorToInt(here.z * Scale);
            _page = _book.Visit(level);
            Scan(here, level * Storey);

            for (int i = -Radius; i < Radius; i++)
            {
                Trace(i, Radius);
                Trace(Radius, -i);
                Trace(-i, -Radius);
                Trace(-Radius, i);
            }

            _page.Arrive(_east, _north, isConnected);
            _places.NotePlaces(_page, _east, _north);
        }

        private void Scan(Vector3 here, float floor)
        {
            Array.Clear(_seen, 0, _seen.Length);
            Array.Clear(_sample, 0, _sample.Length);
            const float Breadth = (Radius + 1f) / Scale;
            var centre = new Vector3(here.x, floor + .7f, here.z);
            var half = new Vector3(Breadth, 1.36f, Breadth);
            int count = Physics.OverlapBoxNonAlloc(centre, half, _nearby, Quaternion.identity, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore);

            while (count == _nearby.Length)
            {
                Array.Resize(ref _nearby, count * 2);
                count = Physics.OverlapBoxNonAlloc(centre, half, _nearby, Quaternion.identity, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore);
            }

            for (int i = 0; i < count; i++)
            {
                if (_nearby[i] is BoxCollider block)
                {
                    SurveyTile type = Classify(block.bounds, floor);

                    if (type != SurveyTile.Blank)
                    {
                        Rasterize(block, type);
                    }
                }

                _nearby[i] = null;
            }
        }

        private SurveyTile Classify(Bounds box, float floor)
        {
            float bottom = box.min.y - floor;
            float top = box.max.y - floor;
            float thickness = box.size.y;
            float narrow = Mathf.Min(box.size.x, box.size.z);
            float span = Mathf.Max(box.size.x, box.size.z);

            if (thickness < .27f && narrow < .49f && span > 1.5f && top > -1.65f && top < 2.67f)
            {
                return SurveyTile.Stairs;
            }

            if (top > -.39f && top <= .154f)
            {
                return SurveyTile.Floor;
            }

            if (thickness < .23f && narrow > 1.4f && Mathf.Abs(top) < 1.85f)
            {
                return SurveyTile.Floor;
            }

            if (bottom > .87f || top < .28f)
            {
                return SurveyTile.Blank;
            }

            if (top < 1.42f && narrow > .43f)
            {
                return SurveyTile.Obstacle;
            }

            return SurveyTile.Wall;
        }

        private void Rasterize(BoxCollider block, SurveyTile type)
        {
            Bounds bounds = block.bounds;
            int left = Mathf.Max(-Radius, Mathf.FloorToInt(bounds.min.x * Scale) - _east);
            int right = Mathf.Min(Radius, Mathf.CeilToInt(bounds.max.x * Scale) - _east);
            int bottom = Mathf.Max(-Radius, Mathf.FloorToInt(bounds.min.z * Scale) - _north);
            int top = Mathf.Min(Radius, Mathf.CeilToInt(bounds.max.z * Scale) - _north);
            Transform basis = block.transform;
            Vector3 axis = basis.right;
            Vector3 size = Vector3.Scale(block.size, basis.lossyScale) * .5f;
            Vector3 origin = bounds.center * Scale;
            float width = Mathf.Abs(size.x) * Scale + .33f;
            float depth = Mathf.Abs(size.z) * Scale + .33f;

            for (int north = bottom; north <= top; north++)
            {
                float dz = _north + north + .5f - origin.z;
                int row = Centre + north * Width;

                for (int east = left; east <= right; east++)
                {
                    float dx = _east + east + .5f - origin.x;

                    if (Mathf.Abs(dx * axis.x + dz * axis.z) > width ||
                        Mathf.Abs(dz * axis.x - dx * axis.z) > depth)
                    {
                        continue;
                    }

                    int index = row + east;

                    if (type > _sample[index])
                    {
                        _sample[index] = type;
                    }
                }
            }
        }

        private void Trace(int east, int north)
        {
            const int Distance = Radius * Radius;
            int walls = 0;

            for (int step = 1; step <= Radius; step++)
            {
                int side = Mathf.RoundToInt(east * step / (float)Radius);
                int ahead = Mathf.RoundToInt(north * step / (float)Radius);

                if (side * side + ahead * ahead > Distance)
                {
                    return;
                }

                int index = Centre + ahead * Width + side;
                SurveyTile tile = _sample[index];

                if (tile == SurveyTile.Blank || walls > 0 && tile != SurveyTile.Wall)
                {
                    return;
                }

                if (_seen[index] == false)
                {
                    _seen[index] = true;
                    _page.Observe(_east + side, _north + ahead, tile);
                }

                if (tile == SurveyTile.Wall)
                {
                    walls++;

                    if (walls == 3)
                    {
                        return;
                    }
                }
            }
        }
    }
}
