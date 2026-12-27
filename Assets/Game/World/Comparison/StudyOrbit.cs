using UnityEngine;

namespace Landing.World
{
    public class StudyOrbit
    {
        private const float Speed = 30f;
        private const float EyeHeight = 1.68f;
        private readonly StudyFloor _floor;
        private readonly PlayerSight _sight;
        private float _bearing;

        public StudyOrbit(StudyFloor floor, PlayerSight sight)
        {
            _floor = floor;
            _sight = sight;
        }

        public bool IsActive { get; private set; }

        public void Reset()
        {
            IsActive = false;
            _bearing = 0;
        }

        public void Advance(FieldInput input, float delta, float playbackDelta)
        {
            if (input.IsBash)
            {
                IsActive = IsActive == false;
                Vector3 offset = _sight.Eye.position - _floor.Centre;
                _bearing = Mathf.Atan2(offset.x, -offset.z) * Mathf.Rad2Deg;
            }

            if (input.Move != Vector2.zero || input.IsJump || input.Lean != 0 || input.IsReload || input.Wheel != 0)
            {
                Reset();
            }

            if (IsActive == false)
            {
                _sight.Advance(input, delta);
                return;
            }

            _sight.Advance(new FieldInput { IsAiming = input.IsAiming }, delta);
            _bearing = Mathf.Repeat(_bearing + Speed * playbackDelta, 360f);
            Vector3 radial = Quaternion.Euler(0, -_bearing, 0) * Vector3.back;
            Vector3 eye = _floor.Centre + radial * StudyFloor.ViewDistance + Vector3.up * EyeHeight;
            _sight.Eye.SetPositionAndRotation(eye, Quaternion.LookRotation(_floor.FocusPoint - eye));
        }
    }
}
