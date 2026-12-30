using UnityEngine;

namespace Landing.World
{
    public class MilaFootwork
    {
        public const float StandingSpan = .051f;
        public const float GuardSpan = .108f;
        public const float KneelingSpan = .077f;
        public const float RestDepth = -.019f;
        private const float BodyHeight = 1.77f;
        private const float PhaseDuration = 4;
        private const float HeelHeight = .083f;
        private const float HipOffset = .054f;
        private const float HipHeight = .473f;
        private const float ThighLength = .219f;
        private const float ShinLength = .215f;
        private Vector4 _motion;
        private float _drive;
        private float _early;
        private bool _isLow;
        private float _shift;
        private float _turnOut;
        private float _plant;
        private float _advance;
        private float _lift;
        private float _pitch;
        private float _width;
        private float _lateral;
        private float _restWidth;
        private float _restDepth;
        private Vector2 _travel;

        public bool IsPaceChanged { get; private set; }
        public Vector4 Hips { get; private set; }
        public Vector4 LeftAnkle { get; private set; }
        public Vector4 RightAnkle { get; private set; }
        public Vector4 LeftKnee { get; private set; }
        public Vector4 RightKnee { get; private set; }

        public void Sample(Vector4 stride, float height, MilaPace pace = default, bool isArmed = false)
        {
            _travel = new Vector2(Mathf.Sin(stride.w), Mathf.Cos(stride.w));
            float beat = stride.x * Mathf.PI * .5f;
            float weight = Mathf.Sin(beat);
            float rise = weight * weight;
            float cycle = pace.Length;
            float run = pace.Run;
            _drive = pace.Drive;
            if (cycle <= 0)
            {
                _drive = 1;
                cycle = MilaGait.WalkCycle;
                if (stride.y == 2)
                {
                    cycle = MilaGait.RunCycle;
                    run = 1;
                }
                else if (stride.y == 3)
                {
                    cycle = MilaGait.LowCycle;
                }
            }

            var motion = new Vector4(_drive, run, cycle, height);
            IsPaceChanged = motion != _motion;
            _motion = motion;
            float still = HipHeight;
            float depth = 0;
            float walk = HipHeight - .006f + .023f * rise;
            float sprint = .448f - .026f * Mathf.Cos((stride.x - .49f) * Mathf.PI);
            float hips = Mathf.Lerp(walk, sprint, run);
            float sway = .012f * weight * Mathf.Lerp(1, .67f, run);
            _shift = -.018f * run;
            _turnOut = .044f;
            float flight = Mathf.InverseLerp(MilaGait.RunCycle, 3.49f, cycle);
            _plant = Mathf.Lerp(2, 1.16f - flight * .22f, run);
            _width = .043f - .005f * run;
            _lift = .046f + .052f * run;
            _pitch = .74f + .36f * run;
            _early = run;
            _restWidth = StandingSpan;
            _restDepth = RestDepth;
            if (isArmed)
            {
                _restWidth = GuardSpan;
            }

            _isLow = stride.y == 3;
            if (_isLow)
            {
                _early = 1;
                _shift = .038f;
                _turnOut = .218f;
                _plant = 2.05f;
                _lift = .031f;
                _pitch = .52f;
                _width = .066f;
                hips = .338f + .016f * rise;
                sway *= 1.69f;
                still = .224f;
                depth = -.134f * (1 - _drive);
                _restWidth = KneelingSpan * .646f;
                _restDepth = RestDepth * .646f;
            }

            _advance = cycle / (PhaseDuration * BodyHeight);
            _lateral = Mathf.Abs(_travel.x);
            _width += _lateral * (_advance * _plant * .173f + .012f);
            Hips = new Vector4(sway * _drive, Mathf.Lerp(still, hips, _drive), depth, BodyHeight / height);
            LeftAnkle = PlaceFoot(stride.x, 1);
            RightAnkle = PlaceFoot(Mathf.Repeat(stride.x + 2, PhaseDuration), -1);
            float ceiling = Mathf.Min(GetCeiling(LeftAnkle, 1), GetCeiling(RightAnkle, -1));
            Vector4 root = Hips;
            float margin = Mathf.Max(0, .012f - Mathf.Abs(ceiling - root.y));
            root.y = Mathf.Min(root.y, ceiling) - margin * margin / .048f;
            Hips = root;
            LeftKnee = BendKnee(LeftAnkle, 1);
            RightKnee = BendKnee(RightAnkle, -1);
        }

        public void Apply(MaterialPropertyBlock properties)
        {
            properties.SetVector("_GaitPace", _motion);
            properties.SetVector("_GaitRoot", Hips);
            properties.SetVector("_LeftAnkle", LeftAnkle);
            properties.SetVector("_RightAnkle", RightAnkle);
            properties.SetVector("_LeftKnee", LeftKnee);
            properties.SetVector("_RightKnee", RightKnee);
        }

        private Vector4 PlaceFoot(float phase, float side)
        {
            float swing = Mathf.InverseLerp(_plant, PhaseDuration, phase);
            float fraction = Mathf.SmoothStep(0, 1, swing);
            float reach = _advance * (.5f * _plant - phase + PhaseDuration * fraction);
            float transfer = .31f + _lateral * .026f;
            float early = Mathf.InverseLerp((1 - transfer) * _plant, _plant, phase);
            float release = Mathf.SmoothStep(0, 1, early);
            float brake = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, transfer * _plant, phase));
            float heel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .29f, swing));
            float lift = Mathf.Sin(Mathf.Lerp(swing, Mathf.Pow(swing, .701f), _early) * Mathf.PI);
            float dropStart = .36f - .12f * _early;
            float dropEnd = .86f - .06f * _early;
            float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(dropStart, dropEnd, swing));

            float angle = GetRoll(release, heel, drop, brake, lift);
            float pivot = -.033f;
            if (angle > 0)
            {
                pivot = .108f;
            }

            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            float y = .003f + HeelHeight * cos + pivot * sin + _lift * lift * lift;
            float roll = HeelHeight * sin + pivot * (1 - cos);
            float x = side * LimitCrossStep(_width + lift * .007f + side * _travel.x * reach);
            float stagger = -.045f * side * _travel.x * (.618f * _travel.y + .382f);
            float z = _travel.y * reach + roll + _shift + stagger;
            var idle = new Vector4(side * _restWidth, HeelHeight + .003f, _restDepth, 0);
            var goal = Vector4.Lerp(idle, new Vector4(x, y, z, angle), _drive);
            return LimitSwing(goal, side, swing);
        }

        private float GetRoll(float release, float heel, float drop, float brake, float lift)
        {
            float angle = _pitch * (.47f * release + .53f * heel) * (1 - drop) - .155f * (1 - brake + drop);
            float back = .133f * (1 - brake + drop) - .259f * release * (1 - drop) + _pitch * .426f * lift * lift;
            float rotation = Mathf.Lerp(angle, back, -_travel.y);
            return rotation * (1 - .725f * _lateral * _lateral);
        }

        private float LimitCrossStep(float distance)
        {
            float minimum = .038f + .008f * _lateral;
            if (distance < minimum)
            {
                return minimum + .006f * (Mathf.Exp((distance - minimum) / .006f) - 1);
            }

            if (distance > .217f)
            {
                return .217f + .028f * (1 - Mathf.Exp((.217f - distance) / .028f));
            }

            return distance;
        }

        private Vector4 LimitSwing(Vector4 foot, float side, float swing)
        {
            if (swing <= 0)
            {
                return foot;
            }

            const float Span = ThighLength + ShinLength;
            float offset = foot.x - Hips.x - side * HipOffset;
            float depth = foot.z - Hips.z;
            float reach = Span * Span - offset * offset - depth * depth;
            float target = Hips.y - Mathf.Sqrt(Mathf.Max(.001f, reach));
            float fraction = Mathf.Clamp01(Mathf.Min(swing, 1 - swing) * 11);
            float lift = Mathf.Max(0, target - foot.y);
            foot.y += lift * Mathf.SmoothStep(0, 1, fraction);
            return foot;
        }

        private float GetCeiling(Vector4 foot, float side)
        {
            const float Span = ThighLength + ShinLength;
            float dx = foot.x - Hips.x - side * HipOffset;
            float dz = foot.z - Hips.z;
            return foot.y + Mathf.Sqrt(Mathf.Max(.001f, Span * Span - dx * dx - dz * dz));
        }

        private float SoftenExtension(float length)
        {
            const float Reach = ThighLength + ShinLength;
            const float Buffer = .017f;
            float amount = Mathf.Max(0, length - Reach + Buffer) / Buffer;
            if (amount > 0)
            {
                return Reach - Buffer * Mathf.Exp(-amount);
            }

            return length;
        }

        private Vector4 BendKnee(Vector4 ankle, float side)
        {
            var hip = new Vector3(Hips.x + side * HipOffset, Hips.y, Hips.z);
            Vector3 axis = (Vector3)ankle - hip;
            float length = Mathf.Max(axis.magnitude, .01f);
            axis /= length;
            float square = ThighLength * ThighLength;
            float span = SoftenExtension(length);
            float along = .5f * (span + (square - ShinLength * ShinLength) / span);
            float bend = Mathf.Sqrt(Mathf.Max(0, square - along * along));
            float pelvis = _travel.x * _travel.y * .32f * _drive;
            float turn = Mathf.Lerp(_turnOut, _turnOut * .35f + .054f, _lateral * _drive);
            var pole = new Vector3(turn * side + pelvis, 0, 1);
            Vector3 direction = Vector3.ProjectOnPlane(pole, axis).normalized;
            Vector3 knee = hip + axis * (along * length / span) + direction * bend;
            return new Vector4(knee.x, knee.y, knee.z, side);
        }
    }
}
