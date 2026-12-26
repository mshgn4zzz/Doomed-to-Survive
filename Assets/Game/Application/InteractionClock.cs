using System;

namespace Landing.Application
{
    public class InteractionClock
    {
        private object _target;
        private float _elapsed;

        public float Fraction { get; private set; }

        public bool TryComplete(object target, bool isHeld, float seconds, float duration)
        {
            if (isHeld == false || target == null || duration < 0)
            {
                Clear();
                return false;
            }

            if (_target != target)
            {
                Clear();
                _target = target;
            }

            _elapsed += seconds;
            Fraction = 1;

            if (duration > 0)
            {
                Fraction = Math.Min(1, _elapsed / duration);
            }

            if (Fraction < 1)
            {
                return false;
            }

            Clear();
            return true;
        }

        public void Clear()
        {
            _target = null;
            _elapsed = 0;
            Fraction = 0;
        }
    }
}
