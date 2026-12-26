using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class Spill
    {
        private readonly Transform _root;
        private readonly Soundstage _audio;
        private readonly string _sound;
        private bool _isFalling;
        private Vector3 _speed;
        private Vector3 _spin;
        private float _floor;
        private float _time;

        public Spill(PropLibrary props, Transform holder, Soundstage audio, int index)
        {
            _audio = audio;
            _sound = "Brass" + index % 3;
            _root = props.Add("Casing", holder, 2);
            _root.gameObject.SetActive(false);
        }

        public void Scatter(Transform eye)
        {
            _root.position = eye.TransformPoint(.178f, -.084f, .52f);
            _root.rotation = eye.rotation;
            _root.gameObject.SetActive(true);
            _speed = eye.right * Random.Range(1.05f, 2.8f) + Vector3.up * Random.Range(1.23f, 2.11f)
                + eye.forward * Random.Range(-1.28f, .31f);
            _spin = Random.onUnitSphere * 748;
            _time = 0;
            _isFalling = true;
            _floor = .011f;

            if (Physics.Raycast(_root.position, Vector3.down, out RaycastHit hit, 3.75f, FieldRig.BuildingMask))
            {
                _floor = hit.point.y + .009f;
            }
        }

        public void Advance(float dt)
        {
            if (_root.gameObject.activeSelf == false)
            {
                return;
            }

            _time += dt;

            if (_time > 4)
            {
                _root.gameObject.SetActive(false);
                return;
            }

            if (_speed.sqrMagnitude < .0001f)
            {
                return;
            }

            _speed.y -= dt * 13.6f;
            Vector3 place = _root.position + _speed * dt;
            _root.Rotate(_spin * dt);

            if (place.y <= _floor)
            {
                place.y = _floor;

                if (_isFalling)
                {
                    _isFalling = false;
                    _audio.At(_sound, place, .21f, Random.Range(.94f, 1.12f), Bus.Guns);
                }

                _speed.y *= -.32f;
                _speed.x *= .55f;
                _speed.z *= .55f;

                if (_speed.y < .74f)
                {
                    _speed = Vector3.zero;
                    _root.rotation = Quaternion.Euler(0, _root.eulerAngles.y, 0);
                }
            }

            _root.position = place;
        }
    }
}
