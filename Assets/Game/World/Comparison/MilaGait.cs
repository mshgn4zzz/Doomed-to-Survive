using UnityEngine;

namespace Landing.World
{
    public class MilaGait
    {
        public const float ArmLead = .35f;
        public const float WalkCycle = 1.53f;
        public const float RunCycle = 2.64f;
        public const float LowCycle = 1.23f;
        private const float SettleSeconds = .154f;
        private readonly PaperActor _ink;
        private float _phase = 1;
        private float _remaining;
        private float _drive;
        private bool _isFast;
        private bool _isLow;

        public MilaGait(PaperActor ink)
        {
            _ink = ink;
        }

        public int Contacts { get; private set; }
        public bool IsFast => _isFast;
        public float Phase => _phase;
        public MilaPace Pace { get; private set; }

        public void Reset()
        {
            _phase = 1;
            _isFast = false;
            _isLow = false;
            Contacts = 0;
            _remaining = 0;
            Pace = default;
        }

        public bool Advance(float distance, float speedSquared, bool isLow)
        {
            float speed = Mathf.Sqrt(speedSquared);
            _isLow = isLow;
            _isFast = isLow == false && (speed > 2.98f || _isFast && speed > 2.49f);
            float length = Mathf.Clamp(.924f + .353f * speed, 1.15f, 3.49f);
            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.13f, 3.98f, speed));
            if (isLow)
            {
                length = Mathf.Clamp(.985f + .184f * speed, 1.063f, 1.495f);
                run = 0;
            }

            _drive = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, 1.81f, speed));
            _remaining = SettleSeconds;
            Pace = new MilaPace(length, _drive, run);
            return AdvancePhase(distance, length);
        }

        public bool AdvanceEntrance(float distance, float progress)
        {
            float ramp = Mathf.Min(progress, 1 - progress);
            _drive = Mathf.SmoothStep(0, 1, Mathf.Clamp01(ramp / .063f));
            Pace = new MilaPace(WalkCycle, _drive, 0);
            return AdvancePhase(distance, WalkCycle);
        }

        public void Settle(float delta)
        {
            if (_remaining <= 0)
            {
                return;
            }

            _remaining = Mathf.Max(0, _remaining - delta);
            float blend = Mathf.SmoothStep(0, 1, _remaining / SettleSeconds);
            Pace = new MilaPace(Pace.Length, _drive * blend, Pace.Run);
            if (_remaining <= 0)
            {
                _isFast = false;
                _phase = 1 + 2 * (Contacts % 2);
            }
        }

        public Vector4 GetStride(Vector3 velocity, Vector3 heading, bool isLow)
        {
            velocity.y = 0;
            heading.y = 0;
            float bearing = Vector3.SignedAngle(heading, velocity, Vector3.down) * Mathf.Deg2Rad;
            float kind = 1;
            if (isLow)
            {
                kind = 3;
            }
            else if (_isFast)
            {
                kind = 2;
            }

            return new Vector4(_phase, kind, 0, bearing);
        }

        public bool IsFinishingStep()
        {
            return _remaining > 0 && _ink.Stride.y > 0;
        }

        public void Show(Vector3 heading, Vector3 observer, bool isLayered = false)
        {
            Draw(heading, observer, _phase, _isFast, _isLow, true, Pace, isLayered);
        }

        public void Approach(Vector3 velocity, Vector3 observer, bool isLayered)
        {
            Vector3 heading = observer - _ink.Pivot.position;
            Vector4 stride = GetStride(velocity, heading, _isLow);
            Draw(heading, observer, _phase, _isFast, _isLow, true, Pace, isLayered, stride.w);
        }

        public void Draw(Vector3 heading, Vector3 observer, float phase, bool isFast, bool isLow, bool isRelief,
            MilaPace pace = default, bool isLayered = false, float bearing = 0)
        {
            int step = Mathf.FloorToInt(phase + ArmLead) % 4;
            DirectionalFrames views = _ink.Views;
            string[][] motion = views.Walking;
            float height = .982f;
            float kind = 1;

            if (isLow)
            {
                motion = views.Creeping;
                height = .719f;
                kind = 3;
            }
            else if (isFast)
            {
                motion = views.Running;
                if (isLayered)
                {
                    motion = views.LayeredRun;
                }

                height = .939f;
                kind = 2;
            }

            if (pace.Length > 0 && pace.Drive < .36f)
            {
                if (isLow == false)
                {
                    motion = views.Walking;
                }

                step = 1 + 2 * Mathf.FloorToInt(phase * .5f) % 4;
            }

            if (Mathf.Cos(bearing) < 0)
            {
                step = (step + 2) % 4;
            }

            string[] row = motion[step];
            string[] reverse = motion[(step + 2) % 4];
            var stride = new Vector4(phase, kind, 0, bearing);
            _ink.ShowDirection(row, heading, observer, height, null, isRelief, stride, opposite: reverse,
                pace: pace);
        }

        private bool AdvancePhase(float distance, float length)
        {
            float next = _phase + 4 * Mathf.Max(0, distance) / length;
            int steps = Mathf.FloorToInt(next * .5f) - Mathf.FloorToInt(_phase * .5f);
            _phase = Mathf.Repeat(next, 4);
            Contacts += steps;
            return steps > 0;
        }
    }
}
