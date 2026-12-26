using System;

namespace Landing.Application
{
    public class SharedHistory
    {
        private const float PauseAfterRescue = 2.92f;
        private const float TimeToRemember = 25;
        private float _weight;

        public SharedMoment Latest { get; private set; }
        public float Pause { get; private set; }
        public int Returns { get; private set; }

        public void Advance(float seconds)
        {
            if (seconds <= 0)
            {
                return;
            }

            Pause = Math.Max(0, Pause - seconds);
            _weight = Math.Max(0, _weight - seconds);
        }

        public void Resume()
        {
            Pause = 0;
        }

        public void Remember(SharedMoment moment)
        {
            switch (moment)
            {
                case SharedMoment.SavedMila:
                case SharedMoment.SavedPlayer:
                    Pause = PauseAfterRescue;
                    _weight = TimeToRemember;
                    break;

                case SharedMoment.Return:
                    Pause = 0;
                    Returns++;
                    _weight = TimeToRemember;
                    break;

                case SharedMoment.Escape:
                    Pause = 0;
                    _weight = TimeToRemember;
                    break;

                default:
                    if (_weight > 0)
                    {
                        return;
                    }

                    break;
            }

            Latest = moment;
        }
    }
}
