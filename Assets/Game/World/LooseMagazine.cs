using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class LooseMagazine
    {
        private const float Gravity = 12.6f;
        private const float BounceSpeed = .89f;
        private readonly Transform _root;
        private readonly Soundstage _audio;
        private readonly Vector3 _start;
        private readonly Vector3 _end;
        private readonly float _fall;
        private readonly float _yaw;
        private float _elapsed;
        private bool _isLanded;

        public LooseMagazine(Transform root, Soundstage audio, Vector3 start, Vector3 end, float yaw)
        {
            _root = root;
            _audio = audio;
            _start = start;
            _end = end;
            _yaw = yaw;
            _fall = Mathf.Sqrt(Mathf.Max(.001f, 2 * (start.y - end.y) / Gravity));
            Advance(0);
        }

        public bool IsAtRest { get; private set; }

        public void Advance(float dt)
        {
            if (IsAtRest)
            {
                return;
            }

            _elapsed += dt;

            if (_elapsed < _fall)
            {
                float t = _elapsed / _fall;
                Vector3 position = Vector3.Lerp(_start, _end, t);
                position.y = _start.y - .5f * Gravity * _elapsed * _elapsed;
                _root.position = position;
                _root.rotation = Quaternion.Euler(82 * (1 - t), _yaw + 64 * t, 210 * t - 120);
                return;
            }

            if (_isLanded == false)
            {
                _isLanded = true;
                _audio.At("Metal", _end, .71f, 1.14f);
            }

            float after = _elapsed - _fall;
            float bounce = Mathf.Max(0, BounceSpeed * after - .5f * Gravity * after * after);
            _root.position = _end + Vector3.up * bounce;
            _root.rotation = Quaternion.Euler(0, _yaw + 64, 90 + 346 * bounce);
            IsAtRest = after >= 2 * BounceSpeed / Gravity;
        }
    }
}
