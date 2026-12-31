namespace Landing.World
{
    public class MilaExposure
    {
        private const double MinimumHold = .1;
        private double _sample = -1;
        private double _next;
        private string _previous;
        private bool _isMirrored;

        public bool CanChange(string visible, bool isFlipped, double now)
        {
            if (_sample != now)
            {
                if (_previous != null && (_previous != visible || isFlipped != _isMirrored))
                {
                    _next = _sample + MinimumHold;
                }

                _sample = now;
                _previous = visible;
                _isMirrored = isFlipped;
            }

            return now + .00001 >= _next;
        }
    }
}
