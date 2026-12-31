using UnityEngine;

namespace Landing.World
{
    public class DrawnElbow
    {
        private const float UpperLength = .151f;
        private const float ForearmLength = .124f;
        private const float GridHeight = 500;
        private const float Unit = 1 / GridHeight;
        private const int HalfArcSamples = 44;
        private const int SampleAngle = 3;
        private const float MinimumUpperLength = 27.5f;
        private const float MaxFoldCosine = .78f;
        private const float HandTurnCosine = .615f;
        private const float GripClearance = 8;
        private const float ChestClearance = 31.52f;
        private const float RestWeight = .821f;
        private const float BoundWeight = .19f;
        private const float DropWeight = 2.71f;
        private const float DirectionWeight = 1082;
        private const float OutwardWeight = 2754;
        private const float FoldWeight = 3864;
        private const float CoverWeight = 3.2f;
        private const float HistoryWeight = 1.43f;
        private const float ElbowSpeed = 294;
        private readonly float _side;
        private readonly Vector2[] _samples = new Vector2[HalfArcSamples * 2 + 1];
        private Vector2 _previous;
        private Vector2 _hold;
        private Vector2 _tangent;
        private float _elapsed = -1;

        public DrawnElbow(float side)
        {
            _side = side;
            for (int i = 0; i < _samples.Length; i++)
            {
                float angle = (i - HalfArcSamples) * SampleAngle * Mathf.Deg2Rad;
                _samples[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }

        public float Depth { get; private set; }

        public void Reset()
        {
            _elapsed = -1;
        }

        public Vector3 Solve(Vector3 shoulder, Vector3 seam, Vector3 centre, Vector3 viewer, float height,
            float spread, float reach, Vector3 hint, float bias, float room, float elapsed,
            float overhead)
        {
            float scale = Unit * height;
            Vector3 start = Project(seam, viewer);
            Vector3 target = Project(centre, viewer);
            Vector2 goal = Turn(target - start) / scale;
            Vector3 guide = GetHinge(shoulder, centre, height, spread, reach);
            Depth = guide.z;
            Vector2 pole = Turn(Project(guide, viewer) - start) / scale;
            float extension = reach / scale;
            float wave = Mathf.InverseLerp(6, 48, goal.y);
            float down = Mathf.InverseLerp(-63, -32, goal.y);
            float relax = (1 - down) * Mathf.InverseLerp(6, -7, goal.x);
            Vector2 natural = GetRest(goal, pole, spread, relax, wave, down);

            float follow = 0;
            float drift = 0;
            float duration = 0;

            if (_elapsed >= 0 && elapsed >= _elapsed)
            {
                duration = elapsed - _elapsed;
                follow = Mathf.InverseLerp(.12f, .013f, duration);
                drift = Vector2.Distance(_hold, goal);
                natural = Vector2.Lerp(natural, _previous, .43f * follow);
            }

            _elapsed = elapsed;
            _hold = goal;

            float outside = Mathf.InverseLerp(-18, -38, goal.x) * Mathf.InverseLerp(-18, -53, goal.y);
            natural = Vector2.Lerp(natural, new Vector2(-14, -32), outside);
            natural = Vector2.Lerp(natural, new Vector2(-32, -25), room);
            Vector2 elbow = ChooseElbow(goal, natural, Turn(hint), spread, extension, wave, relax, bias, follow,
                overhead);
            elbow.x = Mathf.Lerp(elbow.x, Mathf.Min(-ChestClearance, elbow.x), room);
            if (follow > 0)
            {
                float maximum = ElbowSpeed * duration + .24f * drift;
                elbow = Vector2.MoveTowards(_previous, elbow, maximum);
            }

            Vector2 arm = elbow - goal;
            float minimum = (extension + GripClearance) * .918f;
            if (arm.sqrMagnitude < minimum * minimum)
            {
                Vector2 away = Vector2.up;
                if (arm.sqrMagnitude > .076f)
                {
                    away = arm.normalized;
                }

                elbow = goal + away * minimum;
            }

            _previous = elbow;
            _tangent = (goal - elbow).normalized;
            return start + new Vector3(-_side * elbow.x, elbow.y, 0) * scale;
        }

        private Vector2 GetRest(Vector2 goal, Vector2 pole, float spread, float relax, float wave, float down)
        {
            float open = Mathf.Clamp01(1 - goal.x / 47);
            Vector2 natural = new Vector2(-5 - 17 * open * down - 7 * spread, -34 + 13 * wave);
            natural += new Vector2(Mathf.Clamp(goal.x * .119f, -4, 10), 0);
            natural = Vector2.Lerp(natural, pole, .18f);
            return Vector2.Lerp(natural, new Vector2(-6, -31), relax);
        }

        private Vector2 ChooseElbow(Vector2 goal, Vector2 natural, Vector2 heading, float spread, float reach,
            float wave, float relax, float bias, float follow, float overhead)
        {
            float outer = Mathf.InverseLerp(6, -26, goal.x);
            float desired = Mathf.Lerp(26.5f, 19.5f, outer);
            desired = Mathf.Lerp(desired, 19, relax);
            float low = reach * .957f + desired;
            float high = reach + 59 - 4 * bias;
            float widest = -35 - 4 * spread - 9 * overhead;
            float highest = 18 - 6 * wave - 47 * overhead;
            natural = Vector2.Lerp(natural, new Vector2(-25, 30), overhead);
            float lift = Mathf.InverseLerp(-61, -22, goal.y);
            float forward = Mathf.Lerp(-.63f, .134f, lift);
            float outward = 1 - Mathf.InverseLerp(-23, -44, goal.x);
            float flex = Mathf.Lerp(5.61f, 1.94f, outer);
            float align = Mathf.Lerp(48, 3904, bias);
            float turnWeight = Mathf.Lerp(83, 664, bias);
            float exposure = Mathf.Min(12.5f, goal.magnitude * .646f);
            float best = float.MaxValue;
            Vector2 elbow = natural;
            Vector2 offset = goal - natural;

            foreach (Vector2 axis in _samples)
            {
                float extent = Vector2.Dot(offset, axis);
                float length = Mathf.Clamp(extent, low, high);
                Vector2 proposed = goal - axis * length;
                float width = Mathf.Clamp(proposed.x, widest, 14 - 32 * overhead);
                float limit = 38.6f - width * width * .0079f;
                float rise = Mathf.Clamp(-proposed.y, highest, limit);
                Vector2 candidate = new Vector2(width, -rise);
                float over = Vector2.SqrMagnitude(proposed - candidate);
                Vector2 span = goal - candidate;
                float distance = span.magnitude;
                Vector2 direction = span / Mathf.Max(.001f, distance);
                float reachError = distance - Mathf.Clamp(distance, low, high);
                float shortfall = Mathf.Max(0, forward - direction.x);
                shortfall *= outward;
                float pinch = Mathf.Max(0, MinimumUpperLength - candidate.magnitude);
                float facing = Vector2.Dot(direction, heading);
                float turn = Mathf.Max(0, HandTurnCosine - facing);
                float crossing = Mathf.Max(0, Vector2.Dot(direction, -candidate.normalized) - MaxFoldCosine);
                Vector2 inside = -.66f * candidate;
                float point = Mathf.Clamp(Vector2.Dot(inside, direction), 0, distance);
                float hidden = Mathf.Max(0, exposure - (inside - direction * point).magnitude);

                float cost = Vector2.SqrMagnitude(candidate - natural) * RestWeight + over * BoundWeight;
                cost += flex * reachError * reachError + DropWeight * pinch * pinch;
                cost += align * (1 - facing);
                cost += turnWeight * turn * turn;
                cost += DirectionWeight * follow * (1 - Vector2.Dot(direction, _tangent));
                cost += OutwardWeight * shortfall * shortfall + FoldWeight * crossing * crossing;
                cost += CoverWeight * hidden * hidden;
                cost += HistoryWeight * follow * Vector2.SqrMagnitude(candidate - _previous);

                if (cost < best)
                {
                    best = cost;
                    elbow = candidate;
                }
            }

            return elbow;
        }

        private Vector3 GetHinge(Vector3 shoulder, Vector3 centre, float height, float spread, float reach)
        {
            float upper = UpperLength * height;
            float lower = ForearmLength * height + reach;
            Vector3 axis = centre - shoulder;
            float distance = Mathf.Max(.0001f, axis.magnitude);
            axis /= distance;
            float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            along = Mathf.Clamp(along, -.017f, upper);
            float radius = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            var pole = new Vector3(_side * (.5f + spread * .67f), -1.23f, .38f);
            Vector3 down = Vector3.ProjectOnPlane(pole, axis);
            return shoulder + axis * along + down.normalized * radius;
        }

        private Vector2 Turn(Vector3 direction)
        {
            return new Vector2(-_side * direction.x, direction.y);
        }

        private Vector3 Project(Vector3 source, Vector3 eye)
        {
            Vector3 ray = source - eye;
            return eye - ray * (eye.z / Mathf.Max(.06f, ray.z));
        }
    }
}
