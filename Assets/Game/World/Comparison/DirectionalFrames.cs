using UnityEngine;

namespace Landing.World
{
    public class DirectionalFrames
    {
        private const float Hysteresis = 2f;
        private int _count;

        public string[] Standing { get; } = new[] { "Idle", "Turn30", "Turn60", "Side", "Turn120", "Turn150", "Back" };
        public string[] Crouch { get; } = new[] { "LowFront", "LowNear", "LowSide", "LowFar", "LowBack" };
        public string[] Pistol { get; } = new[] { "Ready", "PistolNear", "PistolSide", "PistolFar", "PistolBack" };
        public string[] Rifle { get; } = new[] { "WatchRifle", "RifleNear", "RifleSide", "RifleFar", "RifleBack" };

        public string[][] Walking { get; } = new[]
        {
            new[] { "Front1", "Near3", "Walk3", "Far3", "Away1" },
            new[] { "Front4", "Near4", "Walk4", "Far4", "Away2" },
            new[] { "Front3", "Near1", "Walk1", "Far1", "Away3" },
            new[] { "Front4", "Near2", "Walk2", "Far2", "Away4" }
        };

        public string[][] Running { get; } = new[]
        {
            new[] { "Front1", "Near3", "Sprint2", "Far3", "Away1" },
            new[] { "Front4", "Near4", "Sprint1", "Far4", "Away2" },
            new[] { "Front2", "Near1", "Sprint3", "Far1", "Away3" },
            new[] { "Front4", "Near2", "Sprint4", "Far2", "Away4" }
        };

        public string[][] LayeredRun { get; } = new[]
        {
            new[] { "Front1", "Near1", "Sprint1", "Far1", "Away1" },
            new[] { "Front4", "Near1", "Sprint1", "Far1", "Away2" },
            new[] { "Front2", "Near1", "Sprint1", "Far1", "Away3" },
            new[] { "Front4", "Near1", "Sprint1", "Far1", "Away4" }
        };

        public string[][] Creeping { get; } = new[]
        {
            new[] { "LowFront", "LowNear", "Sneak1", "LowFar", "LowBack" },
            new[] { "LowFront", "LowNear", "Sneak2", "LowFar", "LowBack" },
            new[] { "LowFront", "LowNear", "Sneak3", "LowFar", "LowBack" },
            new[] { "LowFront", "LowNear", "Sneak4", "LowFar", "LowBack" }
        };

        public int Index { get; private set; }
        public bool IsMirrored { get; private set; }
        public int Column { get; private set; }
        public float Angle { get; private set; }
        public float SectorsPerRadian { get; private set; }

        public void Reset()
        {
            Index = 0;
            IsMirrored = false;
            Column = 0;
            Angle = 0;
            SectorsPerRadian = 0;
            _count = 0;
        }

        public void Select(string[] row, Vector3 forward, Vector3 toEye)
        {
            int count = 2 * (row.Length - 1);
            float step = 360f / count;
            toEye.y = 0;
            forward.y = 0;
            float bearing = Angle;

            if (toEye.sqrMagnitude > .0064f && forward.sqrMagnitude > .0001f)
            {
                bearing = Vector3.SignedAngle(forward, toEye, Vector3.up);
            }

            if (_count == count && Mathf.Abs(Mathf.DeltaAngle(Angle, bearing)) <= step * .5f + Hysteresis + .0001f)
            {
                return;
            }

            Index = (Mathf.FloorToInt(bearing / step + .5f) + count) % count;
            _count = count;
            Angle = Index * step;
            SectorsPerRadian = Mathf.Rad2Deg / step;
            IsMirrored = Index > count / 2;
            Column = Index;

            if (IsMirrored)
            {
                Column = count - Index;
            }
        }
    }
}
