namespace Landing.Presentation
{
    public readonly struct ThreatBearing
    {
        private readonly float _rangeSquared;

        public ThreatBearing(float angle, float rise, float rangeSquared, bool isPreparing, int count = 1)
        {
            Angle = angle;
            Rise = rise;
            _rangeSquared = rangeSquared;
            IsPreparing = isPreparing;
            Count = count;
        }

        public float Angle { get; }
        public float Rise { get; }
        public bool IsPreparing { get; }
        public int Count { get; }

        public ThreatBearing Merge(ThreatBearing next)
        {
            ThreatBearing nearest = this;

            if (next._rangeSquared < _rangeSquared)
            {
                nearest = next;
            }

            bool isPreparing = IsPreparing || next.IsPreparing;
            int count = Count + next.Count;
            return new ThreatBearing(nearest.Angle, nearest.Rise, nearest._rangeSquared, isPreparing, count);
        }
    }
}
