using UnityEngine;

namespace Landing.World
{
    public class StudyPlayback
    {
        public const int SampleCount = 15;
        private const float RotationSpeed = 30f;
        private const int AnimationRate = 24;
        private const int WalkSamples = 8;
        private const int ListenFrames = 96;
        private const int FirstWalk = 1;
        private const int FirstListen = 9;
        private const int Crouching = 14;
        private readonly int[] _listenStarts = { 0, 11, 14, 19, 35, 39, 51, 70, 78, 80 };
        private readonly int[] _listenSamples = { 0, 1, 0, 2, 0, 3, 4, 3, 1, 0 };
        private float _seconds;

        public StudyLayout Layout { get; private set; }
        public StudyMotion Motion { get; private set; }
        public float Yaw { get; private set; }
        public int Sample { get; private set; }
        public bool IsRotating { get; private set; }

        public void Reset()
        {
            Layout = StudyLayout.Pair;
            Motion = StudyMotion.Pose;
            IsRotating = false;
            Yaw = 0;
            Sample = 0;
            _seconds = 0;
        }

        public void Advance(FieldInput input, float delta)
        {
            if (input.IsCommand)
            {
                Layout = GetNextLayout(input.IsHeld);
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
                Yaw = Mathf.Repeat(Yaw + input.Wheel * DirectionalFrames.Angle, 360f);
            }

            if (IsRotating)
            {
                Yaw = Mathf.Repeat(Yaw + RotationSpeed * delta, 360f);
            }

            if (input.Selected >= 1 && input.Selected <= 4)
            {
                Motion = (StudyMotion)(input.Selected - 1);
                _seconds = 0;
            }
            else if (input.IsHeld)
            {
                return;
            }

            Sample = GetSample(_seconds);
            _seconds = Mathf.Repeat(_seconds + delta, ListenFrames / (float)AnimationRate);
        }

        public StudyLayout GetNextLayout(bool isHolding)
        {
            switch (Layout)
            {
                case StudyLayout.Pair:
                    return StudyLayout.Sprite;

                case StudyLayout.Sprite:
                    return StudyLayout.Model;

                default:
                    if (isHolding)
                    {
                        return StudyLayout.Sprite;
                    }

                    return StudyLayout.Pair;
            }
        }

        private int GetSample(float time)
        {
            switch (Motion)
            {
                case StudyMotion.Walk:
                    return FirstWalk + Mathf.FloorToInt(time * WalkSamples) % WalkSamples;

                case StudyMotion.Listen:
                    int frame = Mathf.FloorToInt(time * AnimationRate);

                    for (int i = _listenStarts.Length - 1; i >= 0; i--)
                    {
                        if (frame >= _listenStarts[i])
                        {
                            return FirstListen + _listenSamples[i];
                        }
                    }

                    return FirstListen;

                case StudyMotion.Crouch:
                    return Crouching;

                default:
                    return 0;
            }
        }
    }
}
