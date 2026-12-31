using UnityEngine;

namespace Landing.World
{
    public class MilaGait
    {
        public const float WalkCycle = 1.53f;
        public const float RunCycle = 2.64f;
        public const float LowCycle = 1.23f;
        private const float SettleSeconds = .154f;
        private const float RunEntrySpeed = 4.52f;
        private const float RunExitSpeed = 4.23f;
        private const float PlantSeconds = .144f;
        private readonly PaperActor _ink;
        private float _plant;
        private int _leadingFoot;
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
            _plant = 0;
            _leadingFoot = 0;
            Contacts = 0;
            _remaining = 0;
            Pace = default;
        }

        public bool Advance(float distance, float speedSquared, bool isLow, float delta)
        {
            float speed = Mathf.Sqrt(speedSquared);
            bool isFast = isLow == false && (speed > RunEntrySpeed || _isFast && speed > RunExitSpeed);
            AdvanceSupport(isFast, isLow, delta);

            _isLow = isLow;
            _isFast = isFast;
            float length = Mathf.Clamp(.924f + .353f * speed, 1.15f, WalkCycle);
            float run = 0;
            if (isLow)
            {
                length = Mathf.Clamp(.985f + .184f * speed, 1.063f, 1.495f);
            }
            else if (isFast)
            {
                length = Mathf.Clamp(.924f + .353f * speed, RunCycle, 3.49f);
                run = 1;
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
            _plant = 0;
            if (progress > .9f && _drive < .59f)
            {
                Plant(PlantSeconds);
            }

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
                _plant = 0;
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

        public void Show(Vector3 heading, Vector3 observer)
        {
            ShowMovement(heading, observer, 0);
        }

        public void FinishStep(Vector3 observer, float speedSquared)
        {
            if (_isLow == false && (_isFast == false || speedSquared <= RunExitSpeed * RunExitSpeed))
            {
                Plant(_remaining);
            }

            ShowMovement(_ink.Heading, observer, 0);
        }

        public void Approach(Vector3 velocity, Vector3 observer)
        {
            Vector3 heading = observer - _ink.Pivot.position;
            Vector4 stride = GetStride(velocity, heading, _isLow);
            ShowMovement(heading, observer, stride.w);
        }

        public void Draw(Vector3 heading, Vector3 observer, float phase, bool isFast, bool isLow, bool isRelief,
            MilaPace pace = default, float bearing = 0)
        {
            int step = Mathf.FloorToInt(phase) % 4;
            DirectionalFrames views = _ink.Views;
            string[][] motion = views.Walking;
            float kind = 1;

            if (isLow)
            {
                motion = views.Creeping;
                kind = 3;
            }
            else if (isFast)
            {
                motion = views.Running;
                kind = 2;
            }

            if (Mathf.Cos(bearing) < 0)
            {
                step = (step + 2) % 4;
            }

            string[] row = motion[step];
            string[] reverse = motion[(step + 2) % 4];
            var stride = new Vector4(phase, kind, 0, bearing);
            _ink.ShowDirection(row, heading, observer, isRelief: isRelief, stride: stride, opposite: reverse,
                pace: pace);
        }

        private void AdvanceSupport(bool isFast, bool isLow, float delta)
        {
            bool isPushingOff = isFast && _isFast == false && _plant > 0;
            if (isLow || isPushingOff)
            {
                _plant = 0;
            }
            else if ((_remaining <= 0 || _isLow) && isFast == false)
            {
                Plant(PlantSeconds);
            }
            else if (isFast != _isFast && _plant <= 0)
            {
                Plant(PlantSeconds * .5f);
            }
            else
            {
                _plant = Mathf.Max(0, _plant - delta);
            }
        }

        private void Plant(float seconds)
        {
            if (_plant <= 0)
            {
                _leadingFoot = Mathf.FloorToInt(_phase * .5f) % 2;
            }

            _plant = seconds;
        }

        private void ShowMovement(Vector3 heading, Vector3 observer, float bearing)
        {
            if (_plant <= 0)
            {
                Draw(heading, observer, _phase, _isFast, _isLow, true, Pace, bearing);
                return;
            }

            int side = _leadingFoot;
            if (Mathf.Cos(bearing) < 0)
            {
                side = 1 - side;
            }

            string[][] rows = _ink.Views.Landing;
            var stride = new Vector4(_phase, 1, 0, bearing);
            _ink.ShowDirection(rows[side], heading, observer, stride: stride, opposite: rows[1 - side], pace: Pace);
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
