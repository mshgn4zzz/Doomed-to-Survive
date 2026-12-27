using UnityEngine;

namespace Landing.World
{
    public class MilaGait
    {
        private const float WalkCycle = 1.53f;
        private const float RunCycle = 2.64f;
        private const float LowCycle = 1.3f;
        private readonly PaperActor _ink;
        private float _phase = .5f;
        private bool _isFast;
        private bool _isLow;

        public MilaGait(PaperActor ink)
        {
            _ink = ink;
        }

        public int Contacts { get; private set; }
        public bool IsFast => _isFast;
        public float Phase => _phase;

        public void Reset()
        {
            _phase = .5f;
            _isFast = false;
            _isLow = false;
            Contacts = 0;
        }

        public bool Advance(float distance, float speedSquared, bool isLow)
        {
            _isLow = isLow;
            _isFast = isLow == false && (speedSquared > 16 || _isFast && speedSquared > 11);
            float cycle = WalkCycle;

            if (_isFast)
            {
                cycle = RunCycle;
            }

            if (_isLow)
            {
                cycle = LowCycle;
            }

            float next = _phase + 4 * Mathf.Max(0, distance) / cycle;
            int steps = Mathf.FloorToInt(next * .5f) - Mathf.FloorToInt(_phase * .5f);
            _phase = Mathf.Repeat(next, 4);
            Contacts += steps;
            return steps > 0;
        }

        public void Show(Vector3 heading, Vector3 observer)
        {
            Draw(heading, observer, _phase, _isFast, _isLow, true);
        }

        public void Draw(Vector3 heading, Vector3 observer, float phase, bool isFast, bool isLow, bool isRelief)
        {
            int step = Mathf.FloorToInt(phase);
            DirectionalFrames views = _ink.Views;
            string[] row = views.Walking[step];
            float height = .982f;
            float kind = 1;

            if (isLow)
            {
                row = views.Creeping[step];
                height = .719f;
                kind = 3;
            }
            else if (isFast)
            {
                row = views.Running[step];
                height = .939f;
                kind = 2;
            }

            var stride = new Vector4(phase, kind, 0, 0);
            _ink.ShowDirection(row, heading, observer, height, null, isRelief, stride);
        }
    }
}
