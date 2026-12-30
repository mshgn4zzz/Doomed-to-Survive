using System;
using Landing.Application;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class BalconyStage : IDisposable
    {
        public const float IgnitionTime = 2.67f;
        private readonly Camera _camera;
        private readonly BalconyHands _hands;
        private readonly Soundstage _audio;
        private readonly Transform _door;
        private readonly Transform _hero;
        private readonly PaperActor _mila;
        private readonly SpriteRenderer _smoke;
        private readonly Light _flame;
        private readonly Light _spill;
        private readonly BalconyRig _rig;
        private readonly MilaGait _gait;
        private readonly MilaLayers _layers;
        private readonly Vector3 _start = new Vector3(3.418f, .008f, -1.78f);
        private readonly Vector3 _end = new Vector3(-.25f, .008f, 1.796f);
        private readonly Vector3 _balcony = new Vector3(-2.36f, 1.46f, -1.58f);
        private readonly Vector3 _window = new Vector3(-2.87f, 1.39f, 1.53f);
        private readonly Vector3 _greeting = new Vector3(-2.853f, 1.46f, -1.285f);
        private readonly Vector3 _portrait = new Vector3(-1.59f, 1.47f, .24f);
        private readonly Quaternion _outlook = Quaternion.Euler(7.74f, 43.18f, 0);
        private float _elapsed;
        private bool _isReturning;
        private Vector3 _lastEye;
        private Quaternion _lastLook;
        private float _lastFov;

        public BalconyStage(BalconyRig rig, ArtLibrary art, Soundstage audio, BalconyHands hands)
        {
            _camera = rig.Camera;
            _hands = hands;
            _camera.fieldOfView = 45;
            _audio = audio;
            _rig = rig;
            _door = rig.Hinge;
            _spill = new GameObject("Light beyond the stair").AddComponent<Light>();
            _spill.transform.SetParent(rig.Entrance, false);
            _spill.transform.localPosition = new Vector3(.14f, 1.61f, .21f);
            _spill.range = 2.46f;
            _spill.color = new Color(1, .52f, .176f);
            _spill.enabled = false;
            _hero = new GameObject("Mila").transform;
            _mila = new PaperActor(art, _hero, 1.77f, "Idle", true);
            _mila.ObserveFrom(_camera.transform);
            _gait = new MilaGait(_mila);
            _layers = new MilaLayers(_mila, art);
            _hero.gameObject.SetActive(false);
            _smoke = new GameObject("Drift").AddComponent<SpriteRenderer>();
            _smoke.sprite = art.Get("Smoke");
            _smoke.enabled = false;
            _flame = new GameObject("Lighter").AddComponent<Light>();
            _flame.range = .8f;
            _flame.color = new Color(1, .49f, .12f);
            _flame.enabled = false;
            WatchScreen(0);
        }

        public Vector3 FlamePosition => _flame.transform.position;
        public bool IsLighting => _flame.enabled;
        public PaperActor Speaker => _mila;

        public void AlignDrawing(bool isSwitching)
        {
            if (isSwitching)
            {
                _layers.SetEnabled(_layers.IsEnabled == false);
            }

            if (_hero.gameObject.activeSelf && _layers.IsEnabled)
            {
                var frame = new InkFrame(_mila, _elapsed, true);
                _layers.Draw(frame, _camera.transform.position);
            }
        }

        public void Dispose()
        {
            _layers.Dispose();
        }

        public void AdvanceSpeech(float dt)
        {
            Vector3 mouth = _hero.position + Vector3.up * 1.45f;
            _audio.Speech.Advance(dt, mouth, Vector3.Distance(_camera.transform.position, mouth));
        }

        public void WatchScreen(float time)
        {
            const float StartSigh = .43f;
            float sigh = Smooth((time - StartSigh) / 1.53f);
            float distance = .883f + .092f * sigh;
            float angle = 8.67f + 2.65f * sigh;
            Vector3 offset = new Vector3(.009f + sigh * .01f, .108f - .026f * sigh, -distance);
            Quaternion gaze = Quaternion.Euler(angle, -.72f, -.26f * sigh);
            _camera.transform.SetPositionAndRotation(_rig.Monitor.position + offset, gaze);
            _camera.fieldOfView = Mathf.Max(38.1f, 50.8f / Mathf.Max(.65f, _camera.aspect));
            _hands.LiftPack(time);
        }

        public void Enter(float time)
        {
            const float StartWalk = 2.31f;
            const float TravelTime = 4.1f;
            const float Settle = .32f;
            float phase = Mathf.Clamp01((time - StartWalk) / (TravelTime - Settle));
            float curve = Smooth(phase);
            Vector3 previous = _hero.position;
            _hero.gameObject.SetActive(time > 2.16f);
            float walk = curve * .24f + phase * .76f;
            Vector3 first = Vector3.Lerp(_start, new Vector3(3.66f, .008f, .52f), walk);
            Vector3 next = Vector3.Lerp(new Vector3(1.02f, .008f, 1.18f), _end, walk);
            _hero.position = Vector3.Lerp(first, next, walk);
            float angle = 97 * Smooth((time - 1.57f) / .86f) * (1 - Smooth((time - 3.44f) / .82f));
            _door.localRotation = Quaternion.Euler(0, -angle, 0);
            PanToDoor(time);
            _hands.Smoke(time);

            if (time >= StartWalk + TravelTime)
            {
                _mila.Show("Hi");
            }
            else if (phase >= 1)
            {
                _mila.Show("Smile");
            }
            else if (phase > 0)
            {
                FollowSteps(previous, _end - _start, phase);
            }
            else
            {
                _mila.ShowDirection(_mila.Views.Standing, _end - _start, _camera.transform.position);
            }
        }

        public void Converse(int line, float time, float delta)
        {
            _hands.Rest();
            _elapsed += delta;
            _hero.position = _end;
            float zoom = Smooth(_elapsed / 5.55f);
            Vector3 eye = Vector3.Lerp(_greeting, _portrait, zoom);
            eye.y += Mathf.Sin(_elapsed * 1.9f) * .007f;
            _camera.transform.position = eye;
            Vector3 aim = _end + Vector3.up * Mathf.Lerp(.99f, 1.31f, zoom);
            aim += Vector3.right * (.059f * zoom);
            _camera.transform.LookAt(aim);
            _camera.fieldOfView = Mathf.Lerp(47, 42, zoom);
            _flame.enabled = line == 2 && time > IgnitionTime && time < 3.36f;
            Vector3 near = _end + Vector3.up * 1.34f
                + Vector3.ProjectOnPlane(eye - _end, Vector3.up).normalized * .18f;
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
                    frame = "Smile";

                    if (time >= 3.967f)
                    {
                        frame = "Inhale";
                    }
                    else if (time >= 3.437f)
                    {
                        frame = "Draw";
                    }
                    else if (time >= 2.518f)
                    {
                        frame = "Light";
                    }

                    break;

                case 3:
                    frame = "Breathe";

                    if (time > 3.45f)
                    {
                        frame = "Ponder";
                    }
                    else if (time > 1.28f)
                    {
                        frame = "Perch";
                    }

                    break;

                case 4:
                    frame = "Wonder";

                    if (time > 2.678f)
                    {
                        frame = "Inhale";
                    }

                    break;

                case 5:
                    frame = "Startle";

                    if (time > 1.48f)
                    {
                        frame = "Alarm";
                    }

                    break;
            }

            if (line <= 1 || frame == "Smile")
            {
                Mood mood = Mood.Listening;

                if (frame == "Smile")
                {
                    mood = Mood.Amused;
                }

                bool isBlinking = Mathf.Repeat(time + .54f, 3.14f) < .128f;
                _mila.ShowExpression(frame, mood, _audio.Speech.GetOpening(), isBlinking, time, line == 1);
            }
            else if (frame == "Wonder")
            {
                _mila.ShowExpression(frame, Mood.Amused, _audio.Speech.GetOpening(), false, time, false);
            }
            else if (line == 5)
            {
                _mila.ShowExpression(frame, Mood.Worried, _audio.Speech.GetOpening(), false, time, false);
            }
            else
            {
                _mila.Show(frame);
            }

            _mila.Pivot.localPosition = Vector3.up * (.005f * Mathf.Sin(_elapsed * 2.4f));
            _smoke.enabled = line >= 3 && line < 5;

            if (_smoke.enabled)
            {
                float drift = Mathf.Repeat(time * .65f, 1);
                Vector3 origin = near;
                float breeze = .24f;

                if (frame == "Perch" || frame == "Ponder")
                {
                    origin -= _camera.transform.right * .336f + Vector3.up * .694f;
                    breeze = .068f;
                }
                else if (frame == "Wonder")
                {
                    origin -= _camera.transform.right * .436f + Vector3.up * .106f;
                    breeze = .14f;
                }

                _smoke.transform.position = origin - _camera.transform.right * (.044f + drift * breeze)
                    + Vector3.up * (.16f + drift * .43f);
                _smoke.transform.rotation = _camera.transform.rotation;
                _smoke.transform.localScale = Vector3.one * (.227f + drift * .358f);
                _smoke.color = new Color(.86f, .91f, 1, .36f * Mathf.Sin(drift * Mathf.PI));
            }
        }

        public void Leave(float time)
        {
            if (_isReturning == false)
            {
                _isReturning = true;
                _gait.Reset();
                _lastEye = _camera.transform.position;
                _lastLook = _camera.transform.rotation;
                _lastFov = _camera.fieldOfView;
                _rig.Landing.gameObject.SetActive(false);
                _rig.Corridor.gameObject.SetActive(true);
                _spill.enabled = true;
            }

            _smoke.enabled = false;
            _flame.enabled = false;
            float walk = Smooth(time / 2.37f);
            float approach = Smooth((time - .64f) / 2.54f);
            float reveal = Smooth((time - 2.18f) / 1.06f);
            float lean = Smooth((time - 3.16f) / 1.92f);

            var threshold = new Vector3(4.055f, .008f, -1.515f);
            Vector3 previous = _hero.position;
            _hero.position = Vector3.Lerp(_end, threshold, walk);
            Vector3 eye = Vector3.Lerp(_lastEye, new Vector3(-1.91f, 1.42f, -.19f), Smooth(time / .73f));
            eye = Vector3.Lerp(eye, new Vector3(3.47f, 1.53f, .084f), approach);
            eye = Vector3.Lerp(eye, new Vector3(3.645f, 1.465f, -.266f), lean);
            _camera.transform.position = eye;
            Vector3 focus = Vector3.Lerp(_hero.position + Vector3.up * 1.087f,
                new Vector3(3.28f + lean * .151f, 1.239f, -2.056f), Smooth((time - 1.47f) / 2.02f));
            Quaternion gaze = Quaternion.LookRotation(focus - eye);
            _camera.transform.rotation = Quaternion.Slerp(_lastLook, gaze, Smooth(time / .56f));
            float widen = Smooth(time / .95f) * (1 - Smooth((time - 1.57f) / 1.27f));
            _camera.fieldOfView = Mathf.Lerp(_lastFov, 49, approach) + widen * 8 - lean * 5;
            _door.localRotation = Quaternion.Euler(0, -95 * reveal, 0);
            _hands.Reach(time);

            if (walk >= 1)
            {
                Vector3 heading = Vector3.back;

                if (time > 3.53f)
                {
                    float turn = Smooth((time - 3.53f) / .31f);
                    Vector3 overShoulder = Vector3.ProjectOnPlane(eye - threshold, Vector3.up);
                    heading = Vector3.Slerp(Vector3.back, overShoulder.normalized, turn);
                }

                _mila.ShowDirection(_mila.Views.Standing, heading, eye, 1, "Alarm");

                if (_mila.Current == "Alarm")
                {
                    _mila.React(Mood.Worried, _audio.Speech.GetOpening(), time - 3.53f);
                }

                _mila.Pivot.localPosition = Vector3.up * (.005f * Mathf.Sin(time * 2.4f));
            }
            else
            {
                FollowSteps(previous, threshold - _end, walk);
            }

            float light = .81f + .19f * Mathf.Sin(time * 11);
            float blink = Mathf.Clamp01(1 - Mathf.Abs(time - 3.39f) * 11);
            _spill.intensity = reveal * (1.28f + light) * (1 - blink);
        }

        private void PanToDoor(float time)
        {
            float turn = Smooth((time - 1.4f) / 1.79f);
            float pivot = Smooth((time - 1.13f) / 2.66f);
            float returnToRail = Smooth((time - 4.875f) / 1.832f);
            Vector3 eye = Vector3.Lerp(_balcony, _window, pivot);
            eye = Vector3.Lerp(eye, _greeting, returnToRail);
            eye.y += .011f * Mathf.Sin(time * 4.2f);
            Vector3 focus = _hero.position + Vector3.up * Mathf.Lerp(1.115f, .99f, returnToRail);
            float glance = Smooth((time - 3.43f) / 1.25f) * (1 - returnToRail);
            focus -= Vector3.forward * (1.683f * glance);

            Quaternion turnToMila = Quaternion.LookRotation(focus - eye);
            Quaternion gaze = Quaternion.Slerp(_outlook, turnToMila, turn);
            float roll = -.62f * Mathf.Sin(Mathf.PI * turn);
            _camera.transform.SetPositionAndRotation(eye, gaze * Quaternion.Euler(0, 0, roll));
            _camera.fieldOfView = 45 + turn * 2 + glance * 2;
        }

        private float Smooth(float value)
        {
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));
        }

        private void FollowSteps(Vector3 previous, Vector3 destination, float progress)
        {
            Vector3 movement = _hero.position - previous;
            float distance = movement.magnitude;

            if (_gait.AdvanceEntrance(distance, progress))
            {
                int sound = _gait.Contacts % 4;
                _audio.At("Step" + sound, _hero.position, .4f, 1.08f);
            }

            if (distance < .0001f)
            {
                movement = destination;
            }

            _mila.Pivot.localPosition = Vector3.zero;
            _gait.Show(movement.normalized, _camera.transform.position, _layers.IsEnabled);
        }
    }
}
