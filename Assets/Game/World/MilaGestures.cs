using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaGestures : IHandAction
    {
        private readonly Transform _frame;
        private readonly TalkingHands _right;
        private readonly TalkingHands _left;
        private Mood _mood;
        private bool _isHeld;
        private float _elapsed;
        private float _utterance;
        private float _start;
        private Vector3 _body;
        private Vector3 _from;
        private HandGesture _targetLeft;
        private HandGesture _targetRight;
        private HandGesture _lastLeft;
        private HandGesture _lastRight;
        private HandGesture _fromRight;
        private HandGesture _fromLeft;

        public MilaGestures(PropLibrary props, Transform frame, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • conversation").transform;
            _frame.SetParent(frame, false);
            _right = new TalkingHands(props, right, _frame, 1);
            _left = new TalkingHands(props, left, _frame, -1);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public float Elapsed => _elapsed;
        public Vector3 Right => _right.Position;
        public Vector3 Left => _left.Position;
        public Vector3 Body => _body;
        public float RightBend => _right.Bend;
        public float LeftBend => _left.Bend;

        public void Hide()
        {
            if (_frame.gameObject.activeSelf)
            {
                _frame.gameObject.SetActive(false);
            }
        }

        public void Play(Mood mood, float elapsed, float voice, bool isListening, bool isPlanning)
        {
            if (IsVisible == false || elapsed < _elapsed)
            {
                _frame.gameObject.SetActive(true);
                _lastRight = GetRest(1, 0);
                _lastLeft = GetRest(-1, 0);
                _body = Vector3.zero;
                Retarget(mood, isListening, 0);
            }
            else if (_mood != mood || isListening != _isHeld || voice < _utterance)
            {
                Retarget(mood, isListening, elapsed);
            }

            _elapsed = elapsed;
            _utterance = voice;
            float time = Mathf.Floor(voice * 17) / 17;
            float breath = Mathf.Sin(3.21f * elapsed);
            float lean = Ramp(time, .07f, .43f) * (1 - Ramp(time, 1.72f, 2.64f));
            float beat = Ramp(time, .48f, .78f) * (1 - Ramp(time, .86f, 1.28f));
            _targetRight = GetRest(1, breath);
            _targetLeft = GetRest(-1, -breath);
            Vector3 body = new Vector3(.019f, -.009f, .016f);

            switch (mood)
            {
                case Mood.Grateful:
                    ShowHands(time);
                    body = new Vector3(.034f + lean * .024f, -.021f, .015f + beat * .028f);
                    break;

                case Mood.Offended:
                    FoldArms(time);
                    body = new Vector3(-.052f + lean * .021f, .014f, -.038f);
                    break;

                case Mood.Exhausted:
                    WipeBrow(time);
                    body = new Vector3(.062f + beat * .039f, -.05f - .016f * lean, .025f + lean * .02f);
                    break;

                case Mood.Worried:
                    HoldWrist(time);
                    body = new Vector3(.018f + .024f * lean, -.008f, .009f + lean * .035f);
                    break;

                case Mood.Relieved:
                    Exhale(time);
                    body = new Vector3(.015f, -.009f + lean * .017f, .02f - lean * .018f);
                    break;

                case Mood.Amused:
                    Shrug(time);
                    body = new Vector3(.035f + lean * .019f, -.01f + .024f * beat, .009f);
                    break;

                default:
                    if (isPlanning)
                    {
                        Indicate(time);
                        body = new Vector3(.023f + lean * .03f, .005f, -.009f);
                    }

                    break;
            }

            if (isListening)
            {
                float nod = Ramp(elapsed - _start, .04f, .212f) * (1 - Ramp(elapsed - _start, .222f, .47f));
                body.z += .026f * nod;
                if (mood == Mood.Offended)
                {
                    body.z -= .028f * nod;
                }
            }

            body.y += .0057f * breath;
            body.x += .0064f * Mathf.Cos(2.07f * elapsed);
            float progress = Ramp(elapsed - _start, 0, .343f);
            _body = Vector3.Lerp(_from, body, progress);
            _lastLeft = _fromLeft.Blend(_targetLeft, progress);
            _lastRight = _fromRight.Blend(_targetRight, progress);
            SeparateWrists(progress);
        }

        public void Place(Vector3 shoulder)
        {
            _left.Place(shoulder, _lastLeft);
            _right.Place(shoulder, _lastRight);
        }

        private void Retarget(Mood mood, bool isListening, float elapsed)
        {
            _mood = mood;
            _isHeld = isListening;
            _start = elapsed;
            _fromRight = _lastRight;
            _fromLeft = _lastLeft;
            _from = _body;
        }

        private void SeparateWrists(float progress)
        {
            float cross = _fromLeft.Wrist.x - _fromRight.Wrist.x;
            if (cross > 0 && _targetLeft.Wrist.x < _targetRight.Wrist.x)
            {
                float unfold = Mathf.Sin(progress * Mathf.PI);
                _lastLeft.Wrist.z += .134f * unfold;
                _lastRight.Wrist.y -= .044f * unfold;
            }

            const float Span = .08f;
            Vector3 offset = _lastLeft.Wrist - _lastRight.Wrist;
            float clearance = Span * Span - offset.x * offset.x - offset.y * offset.y;
            if (clearance > 0 && offset.z * offset.z < clearance)
            {
                _lastLeft.Wrist.z += Mathf.Sqrt(clearance) - offset.z;
            }
        }

        private HandGesture GetRest(float side, float breath)
        {
            var wrist = new Vector3(side * (.218f + breath * .006f), -.518f, .079f);
            var toward = new Vector3(-.133f * side, -1, .097f + .076f * breath);
            var palm = new Vector3(-.716f * side, .032f, -.562f);
            return new HandGesture(wrist, toward, palm, FingerPose.Relaxed, -.291f);
        }

        private float Ramp(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
        }
    }
}
