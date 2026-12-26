using System.Collections.Generic;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class BalconyStage
    {
        private readonly Camera _camera;
        private readonly Soundstage _audio;
        private readonly Transform _door;
        private readonly Transform _hero;
        private readonly PaperActor _mila;
        private readonly SpriteRenderer _smoke;
        private readonly Light _flame;
        private readonly Light _spill;
        private readonly SpriteRenderer _hall;
        private readonly string[] _steps = { "Walk1", "Walk2", "Walk3", "Walk4" };
        private readonly string[] _depart = { "Away1", "Away2", "Away3", "Away4" };
        private readonly Vector3 _start = new Vector3(3.28f, .008f, -1.85f);
        private readonly Vector3 _end = new Vector3(.21f, .008f, 1.79f);
        private readonly Vector3 _eye = new Vector3(-1.88f, 1.56f, .03f);
        private int _step;
        private float _elapsed;
        private bool _isReturning;
        private Vector3 _lastEye;
        private Quaternion _lastLook;
        private float _lastFov;

        public BalconyStage(BalconyRig rig, ArtLibrary art, Soundstage audio)
        {
            _camera = rig.Camera;
            _camera.fieldOfView = 48;
            _audio = audio;
            _door = Hinge(rig.Entrance);
            _hall = new GameObject("Ninth landing").AddComponent<SpriteRenderer>();
            _hall.transform.SetParent(rig.Entrance, false);
            _hall.transform.localPosition = new Vector3(0, 1.082f, .046f);
            _hall.transform.localRotation = Quaternion.Euler(0, 180, 0);
            _hall.transform.localScale = new Vector3(2.018f, 2.051f, 1);
            _hall.sprite = art.Get("Beyond");
            _hall.enabled = false;
            _spill = new GameObject("Light beyond the stair").AddComponent<Light>();
            _spill.transform.SetParent(rig.Entrance, false);
            _spill.transform.localPosition = new Vector3(.14f, 1.61f, .21f);
            _spill.range = 2.46f;
            _spill.color = new Color(1, .52f, .176f);
            _spill.enabled = false;
            _hero = new GameObject("Mila").transform;
            _mila = new PaperActor(art, _hero, 1.77f, "Idle");
            _hero.gameObject.SetActive(false);
            _smoke = new GameObject("Drift").AddComponent<SpriteRenderer>();
            _smoke.sprite = art.Get("Smoke");
            _smoke.enabled = false;
            _flame = new GameObject("Lighter").AddComponent<Light>();
            _flame.range = .8f;
            _flame.color = new Color(1, .49f, .12f);
            _flame.enabled = false;
            _camera.transform.position = _eye;
            _camera.transform.rotation = Quaternion.Euler(1, 4, 0);
        }

        public void Enter(float time)
        {
            const float TravelTime = 3.42f;
            float phase = Mathf.Clamp01((time - .8f) / TravelTime);
            float curve = Smooth(phase);
            float gait = phase * 7.6f;
            _hero.gameObject.SetActive(time > .68f);
            _hero.position = Vector3.Lerp(_start, _end, curve * .36f + phase * .64f) +
                Vector3.right * (.32f * Mathf.Sin(phase * Mathf.PI));
            float angle = 72 * Smooth((time - .12f) / .86f) * (1 - Smooth((time - 1.54f) / 1.18f));
            _door.localRotation = Quaternion.Euler(0, -angle, 0);
            FollowSteps(gait, true);
            _camera.transform.position = _eye + Vector3.up * (.009f * Mathf.Sin(time * 2));
            Vector3 focus = _hero.position + Vector3.up * 1.27f;
            Quaternion turn = Quaternion.LookRotation(focus - _eye);
            float pan = Smooth((time - .29f) / 1.92f);
            Quaternion rotation = Quaternion.Slerp(Quaternion.Euler(1, 4, 0), turn, pan);
            float roll = -.92f * Mathf.Sin(Mathf.PI * pan);
            _camera.transform.rotation = rotation * Quaternion.Euler(0, 0, roll);
            _camera.fieldOfView = Mathf.Lerp(48, 42, Smooth(phase));

            if (phase > .921f)
            {
                _mila.Show("Smile", true);
            }

            if (phase >= 1)
            {
                _mila.Show("Hi");
            }
        }

        public void Converse(int line, float time, float delta)
        {
            _elapsed += delta;
            _hero.position = _end;
            float zoom = Smooth(_elapsed / 3.5f);
            Vector3 eye = Vector3.Lerp(_eye, new Vector3(-1.14f, 1.53f, .41f), zoom);
            eye.y += Mathf.Sin(_elapsed * 1.9f) * .007f;
            _camera.transform.position = eye;
            Vector3 aim = _end + Vector3.up * Mathf.Lerp(1.27f, 1.345f, zoom);
            aim += Vector3.right * (.09f * zoom);
            _camera.transform.LookAt(aim);
            _camera.fieldOfView = Mathf.Lerp(42, 38, zoom);
            _flame.enabled = line == 2 && time > .53f && time < 1.52f;
            Vector3 near = _end + Vector3.up * 1.46f + (eye - _end).normalized * .23f;
            _flame.transform.position = near;
            _flame.intensity = .55f + Mathf.Sin(time * 29) * .1f;
            string frame = "Idle";

            switch (line)
            {
                case 0:
                    if (time < .58f)
                    {
                        frame = "Hi";
                    }

                    break;

                case 1:
                    frame = "Smile";
                    break;

                case 2:
                    frame = "Light";

                    if (time >= 1.62f)
                    {
                        frame = "Draw";
                    }

                    break;

                case 3:
                case 4:
                    frame = "Draw";

                    if (line == 3 && time > .32f || line == 4 && time < .78f)
                    {
                        frame = "Exhale";
                    }

                    break;

                case 5:
                    frame = "Smile";
                    break;
            }

            bool isMirrored = frame == "Smile";
            _mila.Show(frame, isMirrored);
            _mila.Pivot.localPosition = Vector3.up * (.005f * Mathf.Sin(_elapsed * 2.4f));
            _smoke.enabled = line >= 3 && line < 5;

            if (_smoke.enabled)
            {
                float drift = Mathf.Repeat(_elapsed * .37f, 1);
                _smoke.transform.position = near + _camera.transform.right * (.09f + drift * .15f)
                    + Vector3.up * (.17f + drift * .39f);
                _smoke.transform.rotation = _camera.transform.rotation;
                _smoke.transform.localScale = Vector3.one * (.34f + drift * .52f);
                _smoke.color = new Color(.86f, .91f, 1, .48f * Mathf.Sin(drift * Mathf.PI));
            }
        }

        public void Leave(float time)
        {
            if (_isReturning == false)
            {
                _isReturning = true;
                _step = 0;
                _lastEye = _camera.transform.position;
                _lastLook = _camera.transform.rotation;
                _lastFov = _camera.fieldOfView;
                _hall.enabled = true;
                _spill.enabled = true;
            }

            _smoke.enabled = false;
            _flame.enabled = false;
            float walk = Smooth(time / 2.72f);
            float approach = Smooth(time / 3.18f);
            float reveal = Smooth((time - 2.18f) / 1.06f);
            float lean = Smooth((time - 3.16f) / 1.92f);

            _hero.position = Vector3.Lerp(_end, new Vector3(4.055f, .008f, -1.42f), walk);
            FollowSteps(walk * 8, false);

            if (walk > .954f)
            {
                _mila.Show("Back");
                _mila.Pivot.localPosition = Vector3.up * (.005f * Mathf.Sin(time * 2.4f));
            }

            Vector3 eye = Vector3.Lerp(_lastEye, new Vector3(3.47f, 1.53f, .084f), approach);
            eye = Vector3.Lerp(eye, new Vector3(3.354f, 1.44f, -.547f), lean);
            _camera.transform.position = eye;
            Vector3 focus = Vector3.Lerp(_hero.position + Vector3.up * 1.35f,
                new Vector3(3.28f, 1.239f, -2.056f), Smooth((time - 1.47f) / 2.02f));
            Quaternion gaze = Quaternion.LookRotation(focus - eye);
            _camera.transform.rotation = Quaternion.Slerp(_lastLook, gaze, Smooth(time / .56f));
            _camera.fieldOfView = Mathf.Lerp(_lastFov, 49, approach) - lean * 10;
            _door.localRotation = Quaternion.Euler(0, -95 * reveal, 0);

            float light = .81f + .19f * Mathf.Sin(time * 11);
            float blink = Mathf.Clamp01(1 - Mathf.Abs(time - 3.39f) * 11);
            _spill.intensity = reveal * (1.28f + light) * (1 - blink);
            _hall.color = Color.white * (1 - blink * .72f);
        }

        private float Smooth(float value)
        {
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));
        }

        private void FollowSteps(float gait, bool isLeft)
        {
            int phase = Mathf.FloorToInt(gait * 2) % 4;
            if (isLeft == false && gait > 4)
            {
                _mila.Show(_depart[phase], false, .965f);
            }
            else
            {
                _mila.Show(_steps[phase], isLeft);
            }

            _mila.Pivot.localPosition = Vector3.up * (.023f * Mathf.Abs(Mathf.Sin(Mathf.PI * gait)));
            int step = Mathf.FloorToInt(gait);

            if (step > _step)
            {
                _step = step;
                _audio.At("Step" + step % 4, _hero.position, .4f, 1.08f);
            }
        }

        private Transform Hinge(Transform entrance)
        {
            var hinge = new GameObject("Door • pivot").transform;
            hinge.SetParent(entrance, false);
            hinge.localPosition = new Vector3(-.557f, 0, .073f);
            var parts = new List<Transform>();

            foreach (Transform child in entrance)
            {
                switch (child.name)
                {
                    case "Painted door":
                    case "Foot plate":
                    case "Lower field":
                    case "Raised panel":
                    case "Glazing":
                    case "Textured glass":
                    case "Transom":
                    case "Mullion":
                    case "Bracket":
                    case "Pull":
                        parts.Add(child);
                        break;
                }
            }

            foreach (Transform part in parts)
            {
                part.SetParent(hinge, true);
            }

            return hinge;
        }
    }
}
