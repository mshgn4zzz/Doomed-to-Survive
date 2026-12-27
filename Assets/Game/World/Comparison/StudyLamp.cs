using System;
using UnityEngine;

namespace Landing.World
{
    public class StudyLamp : IDisposable
    {
        private const float SweepSpeed = .89f;
        private const float SweepAngle = 1.53f;
        private const float Reach = 2.27f;
        private readonly Light _light;
        private readonly Vector3 _centre;
        private float _phase;

        public StudyLamp(StudyFloor floor)
        {
            _centre = floor.Centre;
            _light = new GameObject("Mila • test light", typeof(Light)).GetComponent<Light>();
            _light.type = LightType.Spot;
            _light.color = new Color(1f, .795f, .631f);
            _light.range = 6f;
            _light.intensity = 11.4f;
            _light.spotAngle = 80f;
            _light.innerSpotAngle = 55f;
            _light.shadows = LightShadows.Soft;
            _light.shadowBias = .035f;
            _light.shadowNormalBias = .13f;
            _light.shadowNearPlane = .08f;
            Reset();
        }

        public bool IsMoving { get; private set; }
        public bool IsEnabled => _light.enabled;
        public Vector3 Position => _light.transform.position;

        public void Reset()
        {
            // Start across the face. The first sweep then passes through the front.
            _phase = -.71f;
            IsMoving = false;
            _light.enabled = true;
            SetPosition();
        }

        public void Advance(FieldInput input, float delta)
        {
            if (input.IsUse)
            {
                if (_light.enabled == false)
                {
                    Reset();
                }
                else if (IsMoving)
                {
                    _light.enabled = false;
                    IsMoving = false;
                }
                else
                {
                    IsMoving = true;
                }
            }

            if (IsMoving)
            {
                _phase = Mathf.Repeat(_phase + delta * SweepSpeed, Mathf.PI * 2f);
                SetPosition();
            }
        }

        public void Dispose()
        {
            if (_light != null)
            {
                UnityEngine.Object.Destroy(_light.gameObject);
            }
        }

        private void SetPosition()
        {
            float angle = SweepAngle * Mathf.Sin(_phase);
            float height = 1.91f + .57f * Mathf.Cos(2f * _phase);
            Vector3 position = _centre + new Vector3(Mathf.Sin(angle) * Reach, height, -Mathf.Cos(angle) * Reach);
            Vector3 aim = _centre + Vector3.up * 1.01f - position;
            _light.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim));
        }
    }
}
