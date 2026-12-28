using System;

namespace Landing.Application
{
    public class InteractionClock
    {
        private object _target;
        private float _elapsed;
        private bool _isComplete;

        public float Fraction { get; private set; }

        public bool IsHolding(object target)
        {
            return _target == target && Fraction > 0;
        }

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

            if (_isComplete)
            {
                return false;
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

            _isComplete = true;
            Fraction = 0;
            return true;
        }

        public void Clear()
        {
            _isComplete = false;
            _target = null;
            _elapsed = 0;
            Fraction = 0;
        }
    }
}
