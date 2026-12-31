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

        public string[] Sight { get; } = new[] { "AimFront", "Aim", "AimSide", "AimFar", "AimBack" };
        public string[] SightRifle { get; } = new[]
        {
            "AimRifleFront", "AimRifle", "AimRifleSide", "AimRifleFar", "AimRifleBack"
        };

        public string[][] Scout { get; } = new[]
        {
            new[] { "ScoutFront1", "ScoutNear1", "ScoutSide1", "ScoutFar1", "ScoutBack1" },
            new[] { "ScoutFront2", "ScoutNear2", "ScoutSide2", "ScoutFar2", "ScoutBack2" },
            new[] { "ScoutFront3", "ScoutNear3", "ScoutSide3", "ScoutFar3", "ScoutBack3" },
            new[] { "ScoutFront4", "ScoutNear4", "ScoutSide4", "ScoutFar4", "ScoutBack4" }
        };

        public string[][] Patrol { get; } = new[]
        {
            new[] { "PatrolFront1", "PatrolNear1", "PatrolSide1", "PatrolFar1", "PatrolBack1" },
            new[] { "PatrolFront2", "PatrolNear2", "PatrolSide2", "PatrolFar2", "PatrolBack2" },
            new[] { "PatrolFront3", "PatrolNear3", "PatrolSide3", "PatrolFar3", "PatrolBack3" },
            new[] { "PatrolFront4", "PatrolNear4", "PatrolSide4", "PatrolFar4", "PatrolBack4" }
        };

        public string[][] Walking { get; } = new[]
        {
            new[] { "Front1", "Near1", "Walk1", "Far1", "Away1" },
            new[] { "Front2", "Near2", "Walk2", "Far2", "Away2" },
            new[] { "Front3", "Near3", "Walk3", "Far3", "Away3" },
            new[] { "Front4", "Near4", "Walk4", "Far4", "Away4" }
        };

        public string[] Reload { get; } = new[] { "ReloadFront", "Reload", "ReloadSide", "ReloadFar", "ReloadBack" };
        public string[] ReloadRifle { get; } = new[]
        {
            "ReloadRifleFront", "ReloadRifle", "ReloadRifleSide", "ReloadRifleFar", "ReloadRifleBack"
        };

        public string[] Brace { get; } = new[] { "BraceFront", "BraceNear", "BraceSide", "BraceFar", "BraceBack" };
        public string[] BraceRifle { get; } = new[]
        {
            "BraceRifleFront", "BraceRifleNear", "BraceRifleSide", "BraceRifleFar", "BraceRifleBack"
        };

        public string[][] Running { get; } = new[]
        {
            new[] { "RunFront1", "RunNear1", "Sprint1", "RunFar1", "RunBack1" },
            new[] { "RunFront2", "RunNear2", "Sprint2", "RunFar2", "RunBack2" },
            new[] { "RunFront3", "RunNear3", "Sprint3", "RunFar3", "RunBack3" },
            new[] { "RunFront4", "RunNear4", "Sprint4", "RunFar4", "RunBack4" }
        };

        public string[][] Creeping { get; } = new[]
        {
            new[] { "ProwlFront1", "ProwlNear1", "Sneak1", "ProwlFar1", "ProwlBack1" },
            new[] { "ProwlFront2", "ProwlNear2", "Sneak2", "ProwlFar2", "ProwlBack2" },
            new[] { "ProwlFront3", "ProwlNear3", "Sneak3", "ProwlFar3", "ProwlBack3" },
            new[] { "ProwlFront4", "ProwlNear4", "Sneak4", "ProwlFar4", "ProwlBack4" }
        };

        public string[][] Landing { get; } = new[]
        {
            new[] { "LandFront1", "LandNear1", "LandSide1", "LandFar1", "LandBack1" },
            new[] { "LandFront2", "LandNear2", "LandSide2", "LandFar2", "LandBack2" }
        };

        public bool IsLanding { get; private set; }
        public int Index { get; private set; }
        public bool IsMirrored { get; private set; }
        public int Column { get; private set; }
        public float Angle { get; private set; }
        public float SectorsPerRadian { get; private set; }

        public bool IsGunLifted(string[] row)
        {
            return row == Sight || row == SightRifle || row == Reload || row == ReloadRifle;
        }

        public void Reset()
        {
            IsLanding = false;
            Index = 0;
            IsMirrored = false;
            Column = 0;
            Angle = 0;
            SectorsPerRadian = 0;
            _count = 0;
        }

        public void Select(string[] row, Vector3 forward, Vector3 toEye)
        {
            IsLanding = row == Landing[0] || row == Landing[1];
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
