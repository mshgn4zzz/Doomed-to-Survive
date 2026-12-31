using Landing.Application;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class BalconyStage
    {
        public const float IgnitionTime = 2.67f;
        public const float EnterDuration = 11.08f;
        public const float DoorCue = 4.763f;
        public const float ShutCue = 7.96f;
        private const float BalconyView = 55;
        private readonly Camera _camera;
        private readonly string[] _lean = { "RailLean1", "RailLean2", "RailLean3", "RailLean4" };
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
        private readonly Vector3 _start = new Vector3(3.394f, .008f, -2.551f);
        private readonly Vector3 _end = new Vector3(3.28f, .008f, 1.87f);
        private readonly Vector3 _balcony = new Vector3(2.995f, 1.58f, -1.565f);
        private readonly Vector3 _window = new Vector3(1.65f, 1.58f, 1.87f);
        private readonly Quaternion _side = Quaternion.Euler(10.5f, 90, 0);
        private float _elapsed;
        private bool _isReturning;
        private Vector3 _lastEye;
        private Quaternion _lastLook;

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
            const float StartWalk = 6.05f;
            const float StopWalk = 9.18f;
            const float Settle = 10.214f;

            WatchStreet(time);
            _hands.Smoke(time);
            float swing = Smooth((time - 5.57f) / .77f) * (1 - Smooth((time - 7.24f) / .77f));
            _door.localRotation = Quaternion.Euler(0, -97 * swing, 0);
            _hero.gameObject.SetActive(time >= 5.28f);
            if (time < 5.28f)
            {
                _hero.position = _start;
                return;
            }

            float phase = Mathf.InverseLerp(StartWalk, StopWalk, time);
            Vector3 previous = _hero.position;
            Vector3 perch = _end + Vector3.back * .254f;
            _hero.position = Vector3.Lerp(_start, perch, .78f * phase + .22f * Smooth(phase));
            if (time >= Settle)
            {
                _hero.position = _end;
                int index = Mathf.FloorToInt((time - Settle) / .149f);
                if (index < _lean.Length)
                {
                    _mila.Show(_lean[index]);
                }
                else
                {
                    _mila.Show("RailListen");
                }
            }
            else if (phase >= 1)
            {
                float turn = Smooth((time - StopWalk) / .75f);
                Vector3 heading = Quaternion.Euler(0, 180 * turn, 0) * Vector3.forward;
                _mila.ShowDirection(_mila.Views.Standing, heading, _camera.transform.position);
            }
            else if (phase > 0)
            {
                FollowSteps(previous, perch - _start, phase);
            }
            else
            {
                _mila.ShowDirection(_mila.Views.Standing, Vector3.forward, _camera.transform.position);
            }
        }

        public void Converse(int line, float time, float delta)
        {
            _hands.Rest();
            _elapsed += delta;
            _hero.position = _end;
            _camera.transform.SetPositionAndRotation(_window, _side);
            _camera.fieldOfView = BalconyView;
            Mood mood = Mood.Listening;
            bool isListening = line == 1 || line == 3;
            if (line == 4 || line == 2)
            {
                mood = Mood.Amused;
            }
            else if (line == 5)
            {
                mood = Mood.Worried;
            }

            string frame = GetRailPosture(line, time);
            _mila.ShowExpression(frame, mood, _audio.Speech.GetOpening(), false, time, isListening);
            _flame.enabled = _mila.Current == "RailLight" && time >= IgnitionTime && time < 3.27f;
            _flame.transform.position = _mila.GetPalm(.072f, .731f, .121f);
            _flame.intensity = .48f + Mathf.Sin(time * 29) * .096f;
            ShowSmoke(line, time);
        }

        public void Leave(float time)
        {
            if (_isReturning == false)
            {
                _isReturning = true;
                _gait.Reset();
                _lastEye = _camera.transform.position;
                _lastLook = _camera.transform.rotation;
                _rig.Landing.gameObject.SetActive(false);
                _rig.Corridor.gameObject.SetActive(true);
                _spill.enabled = true;
            }

            _smoke.enabled = false;
            _flame.enabled = false;
            float walk = Mathf.InverseLerp(.541f, 2.44f, time);
            float approach = Smooth((time - .71f) / 2.54f);
            float reveal = Smooth((time - 2.18f) / 1.06f);
            float lean = Smooth((time - 3.16f) / 1.92f);

            var threshold = new Vector3(4.055f, .008f, -1.515f);
            Vector3 previous = _hero.position;
            Vector3 pushOff = _end + Vector3.back * .254f;
            _hero.position = Vector3.Lerp(pushOff, threshold, .72f * walk + .28f * Smooth(walk));
            if (walk <= 0)
            {
                _hero.position = _end;
            }

            Vector3 eye = Vector3.Lerp(_lastEye, new Vector3(3.35f, 1.56f, .215f), approach);
            eye = Vector3.Lerp(eye, new Vector3(3.58f, 1.51f, -.26f), lean);
            Vector3 focus = Vector3.Lerp(_hero.position + Vector3.up * 1.16f,
                new Vector3(3.28f + lean * .151f, 1.239f, -2.056f), Smooth((time - 1.36f) / 2.03f));
            Quaternion gaze = Quaternion.LookRotation(focus - eye);
            Quaternion turn = Quaternion.Slerp(_lastLook, gaze, Smooth((time - .16f) / .63f));
            _camera.transform.SetPositionAndRotation(eye, turn);
            _camera.fieldOfView = Mathf.Lerp(BalconyView, 49, reveal);
            _door.localRotation = Quaternion.Euler(0, -95 * reveal, 0);
            _hands.Reach(time);
            if (walk >= 1)
            {
                Vector3 heading = new Vector3(-.263f, 0, -1);
                _mila.ShowDirection(_mila.Views.Standing, heading, eye);
            }
            else if (walk > 0)
            {
                if (previous == _end)
                {
                    previous = pushOff;
                }

                FollowSteps(previous, threshold - pushOff, walk);
            }
            else
            {
                int index = Mathf.Clamp(Mathf.FloorToInt(time / .134f), 0, _lean.Length - 1);
                _mila.Show(_lean[_lean.Length - 1 - index]);
            }

            float light = .81f + .19f * Mathf.Sin(time * 11);
            float blink = Mathf.Clamp01(1 - Mathf.Abs(time - 3.39f) * 11);
            _spill.intensity = reveal * (1.28f + light) * (1 - blink);
        }

        private void WatchStreet(float time)
        {
            float walk = Mathf.Clamp01(time / 2.18f);
            float approach = .59f * walk + .41f * Smooth(walk);
            float pace = approach * Mathf.PI * 5;
            float weight = Mathf.Sin(approach * Mathf.PI);
            Vector3 eye = Vector3.Lerp(_balcony, _window, approach);
            eye.x += Mathf.Sin(pace) * .024f * weight;
            eye.y += Mathf.Sin(pace * 2) * .012f * weight;
            float study = Smooth((time - 2.1f) / .71f) - Smooth((time - 3.39f) / .92f);
            float door = Smooth((time - DoorCue) / 1.47f) - Smooth((time - 7.22f) / 1.58f);
            float neighbour = Smooth((time - 9.47f) / 1.29f);
            float yaw = -18.4f * (1 - Smooth(walk)) + door * 155.7f + 90 * neighbour;
            float pitch = 6.2f + 4.1f * (1 - approach) + 7.4f * study + 2.2f * door + 4.3f * neighbour;
            _camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0));
            _camera.fieldOfView = BalconyView;
        }

        private string GetRailPosture(int line, float time)
        {
            switch (line)
            {
                case 0:
                    if (time > 2.79f)
                    {
                        return "RailListen";
                    }

                    if (time > 1.05f && time < 1.39f)
                    {
                        return "RailGrin";
                    }

                    return "RailChat";

                case 1:
                    if (time > 1.19f && time < 1.88f)
                    {
                        return "RailGrin";
                    }

                    return "RailListen";

                case 2:
                    if (time >= 3.72f)
                    {
                        return "RailDraw";
                    }

                    if (time >= 3.3f)
                    {
                        return "RailKindle";
                    }

                    if (time >= IgnitionTime)
                    {
                        return "RailLight";
                    }

                    if (time > 2.315f && _audio.Speech.IsSpeaking == false)
                    {
                        return "RailLift";
                    }

                    return "RailChat";

                case 3:
                    if (time < .98f)
                    {
                        return "RailExhale";
                    }

                    if (time < 2.61f)
                    {
                        return "RailRest";
                    }

                    return "RailListen";

                case 4:
                    if (time < .57f)
                    {
                        return "RailLaugh";
                    }

                    if (time > 2.93f)
                    {
                        return "RailGrin";
                    }

                    return "RailChat";

                default:
                    if (time < .39f || time > 2.71f)
                    {
                        return "RailAlarm";
                    }

                    return "RailWarn";
            }
        }

        private void ShowSmoke(int line, float time)
        {
            _smoke.enabled = line >= 3 && line < 5;
            if (_smoke.enabled == false)
            {
                return;
            }

            float drift = Mathf.Repeat(_elapsed * .65f, 1);
            float breeze = .072f;
            float opacity = .126f;
            Vector3 origin = _mila.GetPalm(.041f, .34f, .032f);
            if (_mila.Current == "RailExhale")
            {
                drift = Mathf.Clamp01(time / .98f);
                origin = _mila.GetPalm(.074f, .769f, .032f);
                breeze = .31f;
                opacity = .25f;
            }
            else if (_mila.Current == "RailRest")
            {
                origin = _mila.GetPalm(.17f, .56f, .032f);
            }
            else if (_mila.Current == "RailLaugh")
            {
                origin = _mila.GetPalm(.16f, .656f, .032f);
            }

            _smoke.transform.position = origin + _camera.transform.right * (.021f + drift * breeze)
                + Vector3.up * (.048f + drift * .285f);
            _smoke.transform.rotation = _camera.transform.rotation;
            _smoke.transform.localScale = Vector3.one * (.157f + drift * .239f);
            _smoke.color = new Color(.86f, .91f, 1, opacity * Mathf.Sin(drift * Mathf.PI));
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
            _gait.Show(movement.normalized, _camera.transform.position);
        }
    }
}
