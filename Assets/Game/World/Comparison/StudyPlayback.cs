using UnityEngine;

namespace Landing.World
{
    public class StudyPlayback
    {
        private const float RotationSpeed = 30f;
        private const float WheelDegrees = 7.5f;
        private float _seconds;
        private float _phase;
        private bool _isWatching;

        public bool Relief { get; private set; } = true;
        public StudyMotion Motion { get; private set; }
        public float Yaw { get; private set; }
        public float Phase => _phase;
        public float Seconds => _seconds;
        public int Sample { get; private set; }
        public bool IsWatching { get; private set; }
        public bool IsLayered { get; private set; }
        public bool IsSeparated { get; private set; }
        public bool IsRotating { get; private set; }
        public bool IsFieldPage => Motion >= StudyMotion.Talk;
        public float ListenYaw { get; private set; }
        public string Expression { get; private set; } = "Idle";

        public void Reset()
        {
            Relief = true;
            _isWatching = false;
            IsWatching = false;
            IsLayered = false;
            IsSeparated = false;
            Motion = StudyMotion.Pose;
            IsRotating = false;
            Yaw = 0;
            _seconds = 0;
            _phase = 0;
            Sample = 0;
            ListenYaw = 0;
            Expression = "Idle";
        }

        public void Advance(FieldInput input, float delta)
        {
            if (input.IsMap)
            {
                IsLayered = IsLayered == false;
                IsSeparated = false;
            }

            if (input.IsRecall)
            {
                IsLayered = true;
                IsSeparated = IsSeparated == false;
            }

            if (input.IsCommand)
            {
                Relief = Relief == false;
            }

            if (input.IsBash)
            {
                IsRotating = false;
            }

            if (input.IsReload)
            {
                IsRotating = IsRotating == false;
            }

            if (input.Wheel != 0)
            {
                IsRotating = false;
                Yaw = Mathf.Repeat(Yaw + input.Wheel * WheelDegrees, 360f);
            }

            if (IsRotating)
            {
                Yaw = Mathf.Repeat(Yaw + RotationSpeed * delta, 360f);
            }

            if (input.IsPack || input.Selected >= 1 && input.Selected <= 10)
            {
                int slot = Mathf.Max(0, input.Selected - 1);
                if (IsFieldPage != input.IsPack)
                {
                    slot += (int)StudyMotion.Talk;
                }

                Motion = (StudyMotion)slot;
                _seconds = 0;
                _phase = 0;
            }
            else if (input.IsHeld == false)
            {
                float period = 4;
                if (IsFieldPage)
                {
                    period = GetFieldDuration();
                }

                _seconds = Mathf.Repeat(_seconds + delta, period);
                _phase = Mathf.Repeat(_phase + delta * GetCadence(), 4f);
            }

            if (input.IsPoint && CanWatch())
            {
                _isWatching = IsWatching == false;
                IsLayered = true;
                IsSeparated = false;
            }

            IsWatching = _isWatching && IsLayered && CanWatch();
            Sample = Mathf.FloorToInt(_phase);
            if (Motion == StudyMotion.Walk || Motion == StudyMotion.Run || Motion == StudyMotion.Sneak)
            {
                Sample = Mathf.FloorToInt(_phase + MilaGait.ArmLead) % 4;
            }

            ListenYaw = 55f * (Ease(.52f, 1.16f) - Ease(1.86f, 2.64f));
            Expression = GetExpression();
        }

        public bool CanWatch()
        {
            return Motion == StudyMotion.Walk || Motion == StudyMotion.Run ||
                Motion == StudyMotion.Escort || Motion == StudyMotion.Pose;
        }

        public float GetShotAge()
        {
            const float Start = .612f;
            const float Interval = .119f;
            float age = _seconds - Start;
            if (Motion == StudyMotion.Carbine && age > Interval)
            {
                age -= Interval;
                if (age > Interval)
                {
                    age -= Interval;
                }
            }

            return age;
        }

        public float GetReloadPhase()
        {
            float duration = 1.62f;
            if (Motion == StudyMotion.Carbine)
            {
                duration = 2.13f;
            }

            return (_seconds - 1.488f) / duration;
        }

        private float GetFieldDuration()
        {
            switch (Motion)
            {
                case StudyMotion.Talk:
                    return 17.5f;

                case StudyMotion.Medicine:
                case StudyMotion.Lunch:
                    return 2.45f;

                case StudyMotion.Decant:
                    return 3.124f;

                case StudyMotion.Tablets:
                case StudyMotion.Roll:
                    return 1.614f;

                case StudyMotion.Defend:
                    return 1.849f;

                default:
                    return 2.04f;
            }
        }

        private float GetCadence()
        {
            if (Motion == StudyMotion.Run)
            {
                return 10.5f;
            }

            if (Motion == StudyMotion.Sneak || Motion == StudyMotion.Escort)
            {
                return 5.2f;
            }

            return 8;
        }

        private string GetExpression()
        {
            if (_seconds >= .33f && _seconds < .46f || _seconds >= 3.21f && _seconds < 3.32f)
            {
                return "Blink";
            }

            if (_seconds >= 2.45f && _seconds < 3.12f)
            {
                return "Alarm";
            }

            return "Idle";
        }

        private float Ease(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, _seconds));
        }
    }
}
