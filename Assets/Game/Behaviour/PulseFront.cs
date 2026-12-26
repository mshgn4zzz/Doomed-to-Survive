using System;

namespace Landing.Behaviour
{
    public class PulseFront
    {
        public const float Reach = 18;
        public const float Speed = 8.6f;
        public const float Height = .32f;
        public const float StaminaCost = 33;
        public const float Damage = 17;
        public const float Clearance = .21f;
        private bool _isPastPlayer;
        private bool _isPastPartner;

        public float Radius { get; private set; }
        public bool IsSpent { get; private set; }

        public void Advance(float seconds)
        {
            Radius = Math.Min(Reach, Radius + Math.Max(0, seconds) * Speed);
            IsSpent = Radius >= Reach;
        }

        public bool TryPass(bool isPartner, float distance, float elevation, bool isBlocked)
        {
            if (distance - Clearance > Radius || HasPassed(isPartner))
            {
                return false;
            }

            if (isPartner)
            {
                _isPastPartner = true;
            }
            else
            {
                _isPastPlayer = true;
            }

            return isBlocked == false && Math.Abs(elevation) < Height;
        }

        public bool HasPassed(bool isPartner)
        {
            if (isPartner)
            {
                return _isPastPartner;
            }

            return _isPastPlayer;
        }
    }
}
