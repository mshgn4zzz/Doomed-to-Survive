using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class RattleFlight
    {
        private const float BodyRadius = .054f;
        private const float Separation = .004f;
        private const float Life = 4.65f;
        private const float Step = 1f / 94;
        private const float Gravity = 14.5f;
        private readonly FieldFeedback _feedback;
        private readonly Soundstage _audio;
        private readonly Transform _can;
        private Vector3 _velocity;
        private float _remaining;
        private float _ring;
        private int _clinks;
        private bool _isResting;

        public RattleFlight(Transform can, FieldFeedback feedback, Soundstage audio)
        {
            _can = can;
            _feedback = feedback;
            _audio = audio;
            _can.gameObject.SetActive(false);
        }

        public bool IsActive => _can.gameObject.activeSelf;
        public Vector3 Position => _can.position;
        public int Contacts { get; private set; }

        public void Throw(Transform eye)
        {
            Vector3 release = eye.TransformVector(.088f, -.06f, .461f);
            float distance = release.magnitude;
            Vector3 axis = release.normalized;

            if (Physics.SphereCast(eye.position, BodyRadius, axis, out RaycastHit hit, distance,
                FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0, hit.distance - Separation);
            }

            _can.SetPositionAndRotation(eye.position + axis * distance, eye.rotation * Quaternion.Euler(19, -25, 16));
            _can.gameObject.SetActive(true);
            _velocity = eye.forward * 10.6f + Vector3.up * 2.26f;
            _remaining = Life;
            _ring = 0;
            _clinks = 0;
            Contacts = 0;
            _isResting = false;
        }

        public void Advance(float dt)
        {
            if (IsActive == false || dt <= 0)
            {
                return;
            }

            _remaining -= dt;

            if (_remaining <= 0)
            {
                _can.gameObject.SetActive(false);
                return;
            }

            _ring = Mathf.Max(0, _ring - dt);
            float time = dt;

            while (time > 0 && _isResting == false)
            {
                float slice = Mathf.Min(time, Step);
                Move(slice);
                time -= slice;
            }

            if (_ring <= 0 && Contacts > 0 && _clinks < 5)
            {
                Clink();
            }
        }

        public void Stop()
        {
            _can.gameObject.SetActive(false);
            _remaining = 0;
        }

        private void Move(float dt)
        {
            _velocity.y -= Gravity * dt;
            Vector3 movement = _velocity * dt;
            _can.Rotate(482 * dt, -137 * dt, 211 * dt, Space.Self);

            if (movement.sqrMagnitude < .00000001f)
            {
                return;
            }

            if (Physics.SphereCast(Position, BodyRadius, movement.normalized, out RaycastHit collision,
                movement.magnitude, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore) == false)
            {
                _can.position += movement;
                return;
            }

            Contacts++;
            _can.position += movement.normalized * collision.distance + collision.normal * Separation;
            float approach = Vector3.Dot(_velocity, collision.normal);
            Vector3 tangent = _velocity - approach * collision.normal;
            _velocity = tangent * .58f + Mathf.Max(0, -approach) * .32f * collision.normal;

            if (collision.normal.y > .7f && _velocity.sqrMagnitude < 1.12f)
            {
                _isResting = true;
                _can.rotation = Quaternion.FromToRotation(_can.up, collision.normal) * _can.rotation;
            }

            if (_ring <= 0 && _clinks < 5)
            {
                Clink();
            }
        }

        private void Clink()
        {
            float radius = 16.5f - _clinks * 1.48f;
            _feedback.Hear(Position, radius, true);
            float gain = .69f - .084f * _clinks;
            float pitch = 1.09f + .12f * (_clinks % 2);
            _audio.At("impactMetal_light_001", Position, gain, pitch);
            _ring = .34f + .174f * _clinks;
            _clinks++;
        }
    }
}
