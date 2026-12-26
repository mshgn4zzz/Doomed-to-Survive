using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class Spill
    {
        private readonly Transform _root;
        private readonly Transform _brass;
        private readonly Transform _shell;
        private readonly Soundstage _audio;
        private readonly string _sound;
        private bool _isFalling;
        private bool _isShell;
        private Vector3 _speed;
        private Vector3 _spin;
        private float _time;
        private float _radius;

        public Spill(PropLibrary props, Transform holder, Soundstage audio, int index)
        {
            _audio = audio;
            _sound = "Brass" + index % 3;
            _root = new GameObject("Ejection").transform;
            _root.SetParent(holder, false);
            _brass = props.Add("Casing", _root, 2);
            _brass.localPosition = Vector3.down * .019f;
            _shell = props.Add("Pump.Shell", _root, 2);
            _shell.localPosition = new Vector3(0, .009f, -.118f);
            _root.gameObject.SetActive(false);
        }

        public void Scatter(Transform eye, bool isShell)
        {
            _isShell = isShell;
            _radius = .009f;

            if (isShell)
            {
                _radius = .016f;
            }

            _brass.gameObject.SetActive(isShell == false);
            _shell.gameObject.SetActive(isShell);
            Vector3 launch = eye.TransformPoint(.178f, -.084f, .448f);

            if (Physics.Linecast(eye.position, launch, out RaycastHit wall, FieldRig.BuildingMask))
            {
                launch = wall.point + wall.normal * (_radius + .005f);
            }

            _root.SetPositionAndRotation(launch, eye.rotation);
            _root.gameObject.SetActive(true);
            _speed = eye.right * Random.Range(1.05f, 2.8f) + Vector3.up * Random.Range(1.23f, 2.11f)
                + eye.forward * Random.Range(-1.28f, .31f);
            _spin = Random.onUnitSphere * 748;
            _time = 0;
            _isFalling = true;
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
            Vector3 step = _speed * dt;
            Vector3 place = _root.position + step;
            _root.Rotate(_spin * dt);

            if (Physics.SphereCast(_root.position, _radius, step.normalized, out RaycastHit contact,
                step.magnitude, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 normal = contact.normal;
                place = contact.point + normal * (_radius + .0007f);

                if (_isFalling)
                {
                    _isFalling = false;
                    _audio.At(_sound, place, .21f, Random.Range(.94f, 1.12f), Bus.Guns);
                }

                float impulse = Mathf.Max(0, -Vector3.Dot(_speed, normal));
                _speed = Vector3.ProjectOnPlane(_speed, normal) * .55f + normal * (.32f * impulse);
                _spin *= .55f;

                if (normal.y > .84f && impulse < 2.2f)
                {
                    _speed = Vector3.zero;
                    float pitch = 90;

                    if (_isShell)
                    {
                        pitch = 0;
                    }

                    _root.rotation = Quaternion.FromToRotation(Vector3.up, normal) *
                        Quaternion.Euler(pitch, _root.eulerAngles.y, 0);
                }
            }

            _root.position = place;
        }
    }
}
