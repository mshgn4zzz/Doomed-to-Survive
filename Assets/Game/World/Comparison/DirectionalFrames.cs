using UnityEngine;

namespace Landing.World
{
    public class DirectionalFrames
    {
        public const int Count = 64;
        public const float Angle = 360f / Count;
        private const float HoldMargin = .12f;
        private const float MinimumRadius = .08f;
        private bool _isSet;

        public int Index { get; private set; }

        public void Reset()
        {
            Index = 0;
            _isSet = false;
        }

        public int Select(Vector3 observerInLocalSpace)
        {
            float x = observerInLocalSpace.x;
            float z = observerInLocalSpace.z;

            if (x * x + z * z < MinimumRadius * MinimumRadius)
            {
                return Index;
            }

            float yaw = Mathf.Atan2(-x, z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(Index * Angle, yaw);

            if (_isSet && Mathf.Abs(delta) <= Angle * (.5f + HoldMargin))
            {
                return Index;
            }

            int closest = Mathf.FloorToInt(yaw / Angle + .5f);
            Index = (closest + Count) % Count;
            _isSet = true;
            return Index;
        }
    }
}
