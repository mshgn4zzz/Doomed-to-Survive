using System;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class SoundWave : IDisposable
    {
        private const int Sectors = 256;
        private const float WaveLevel = .18f;
        private readonly AttackInk _ink;
        private readonly PulseFront _front = new PulseFront();
        private readonly Vector3 _center;

        public SoundWave(ArtLibrary art, Vector3 source)
        {
            _center = source + Vector3.up * WaveLevel;
            _ink = new AttackInk(art.Signal, "Voice", _center);
            BuildFront();
            _ink.Show(0, true);
        }

        public float Radius => _front.Radius;
        public bool IsExpired => _front.IsSpent;

        public void Advance(float dt)
        {
            _front.Advance(dt);
            _ink.Show(_front.Radius, true);
        }

        public bool IsApproaching(Vector3 feet)
        {
            if (_front.HasPassed(true) || Mathf.Abs(feet.y + WaveLevel - _center.y) >= PulseFront.Height)
            {
                return false;
            }

            float distance = GetDistance(feet);
            float time = (distance - PulseFront.Clearance - _front.Radius) / PulseFront.Speed;
            return time >= 0 && time <= .29f && distance <= PulseFront.Reach && IsBlocked(feet) == false;
        }

        public bool TryPass(bool isPartner, Vector3 feet)
        {
            if (_front.HasPassed(isPartner))
            {
                return false;
            }

            float rise = feet.y + WaveLevel - _center.y;
            return _front.TryPass(isPartner, GetDistance(feet), rise, IsBlocked(feet));
        }

        public void Dispose()
        {
            _ink.Dispose();
        }

        private float GetDistance(Vector3 point)
        {
            return Vector3.ProjectOnPlane(point - _center, Vector3.up).magnitude;
        }

        private bool IsBlocked(Vector3 point)
        {
            point.y = _center.y;
            return Physics.Linecast(_center, point, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore);
        }

        private void BuildFront()
        {
            var points = new Vector3[Sectors + 1];
            var indices = new int[Sectors * 3];

            for (int i = 0; i < Sectors; i++)
            {
                float angle = 2 * Mathf.PI * i / Sectors;
                var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float length = PulseFront.Reach;

                if (Physics.Raycast(_center, direction, out RaycastHit hit, length, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore))
                {
                    length = hit.distance;
                }

                points[i + 1] = direction * length;
                indices[i * 3] = 0;
                indices[i * 3 + 1] = 1 + (i + 1) % Sectors;
                indices[i * 3 + 2] = i + 1;
            }

            _ink.SetPath(points, indices);
        }
    }
}
