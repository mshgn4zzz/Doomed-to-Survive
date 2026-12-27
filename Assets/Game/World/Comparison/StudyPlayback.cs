using UnityEngine;

namespace Landing.World
{
    public sealed class StudyPlayback
    {
        private const float RotationSpeed = 30f;
        private const float WheelDegrees = 7.5f;
        private float _seconds;

        public bool Relief { get; private set; } = true;
        public StudyMotion Motion { get; private set; }
        public float Yaw { get; private set; }
        public int Sample => Mathf.FloorToInt(_seconds * 8) % 4;
        public bool IsRotating { get; private set; }
        public float ListenYaw => 55f * (Ease(.52f, 1.16f) - Ease(1.86f, 2.64f));
        public string Expression
        {
            get
            {
                if (_seconds >= .33f && _seconds < .46f || _seconds >= 3.21f && _seconds < 3.32f)
                    return "Blink";
                if (_seconds >= 2.45f && _seconds < 3.12f)
                    return "Alarm";
                return "Idle";
            }
        }

        public void Reset()
        {
            Relief = true;
            Motion = StudyMotion.Pose;
            IsRotating = false;
            Yaw = 0;
            _seconds = 0;
        }

        public void Advance(FieldInput input, float delta)
        {
            if (input.IsCommand)
                Relief = !Relief;
            if (input.IsBash)
                IsRotating = false;
            if (input.IsReload)
                IsRotating = !IsRotating;
            if (input.Wheel != 0)
            {
                IsRotating = false;
                Yaw = Mathf.Repeat(Yaw + input.Wheel * WheelDegrees, 360f);
            }

            if (IsRotating)
                Yaw = Mathf.Repeat(Yaw + RotationSpeed * delta, 360f);
            if (input.Selected >= 1 && input.Selected <= 4)
            {
                Motion = (StudyMotion)(input.Selected - 1);
                _seconds = 0;
            }
            else if (!input.IsHeld)
            {
                _seconds = Mathf.Repeat(_seconds + delta, 4f);
            }
        }

        private float Ease(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, _seconds));
        }
    }
}
