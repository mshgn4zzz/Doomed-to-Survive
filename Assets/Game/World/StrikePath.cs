using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public struct StrikePath
    {
        public Vector3 Wind;
        public Vector3 WindAngle;
        public Vector3 Impact;
        public Vector3 ImpactAngle;
        public Vector3 End;
        public Vector3 EndAngle;
        public Vector3 Support;
        public Vector3 Rebound;

        public void SetPath(WeaponCycle arms)
        {
            WeaponId weapon = arms.Current.Id;
            bool isHeavy = arms.Action == WeaponMotion.Heavy;
            bool isReverse = arms.SwingCount % 2 == 0;

            if (arms.Action == WeaponMotion.Shove)
            {
                SetBash(weapon);
                return;
            }

            switch (weapon)
            {
                case WeaponId.Hatchet:
                    SetChop(isHeavy, isReverse);
                    break;

                case WeaponId.Pipe:
                    SetSweep(isHeavy, isReverse);
                    break;

                default:
                    SetCut(isHeavy, isReverse);
                    break;
            }
        }

        private void SetBash(WeaponId weapon)
        {
            Rebound = new Vector3(.054f, -.024f, -.105f);

            switch (weapon)
            {
                case WeaponId.Pistol:
                    Wind = new Vector3(.204f, -.174f, .319f);
                    WindAngle = new Vector3(-19, -11, 23);
                    SetCentre(new Vector3(9, -28, 12), new Vector3(0, .093f, .224f), .817f);
                    End = new Vector3(.054f, -.116f, .631f);
                    EndAngle = new Vector3(18, -36, 7);
                    return;

                case WeaponId.Pump:
                case WeaponId.Carbine:
                    Wind = new Vector3(.217f, -.156f, .38f);
                    WindAngle = new Vector3(-12, -38, -7);
                    SetCentre(new Vector3(6, -112, -15), new Vector3(0, .037f, -.299f), .743f);
                    End = new Vector3(-.338f, -.045f, .662f);
                    EndAngle = new Vector3(11, -129, -17);
                    return;

                default:
                    Wind = new Vector3(.281f, -.138f, .317f);
                    WindAngle = new Vector3(24, 26, -17);
                    SetCentre(new Vector3(-5, -63, 24), new Vector3(-.024f, .028f, .042f), .691f);
                    End = new Vector3(-.07f, -.08f, .696f);
                    EndAngle = new Vector3(-12, -71, 23);
                    return;
            }
        }

        private void SetCut(bool isHeavy, bool isReverse)
        {
            Rebound = new Vector3(.036f, .023f, -.119f);

            if (isHeavy)
            {
                Wind = new Vector3(.183f, -.063f, .312f);
                WindAngle = new Vector3(69, -11, 17);
                SetCentre(new Vector3(77, -14, 8), new Vector3(0, .346f, -.015f), 1.029f);
                End = new Vector3(.083f, -.101f, .723f);
                EndAngle = new Vector3(86, -8, 4);
                return;
            }

            var blade = new Vector3(0, .287f, .021f);

            if (isReverse)
            {
                Wind = new Vector3(-.184f, -.152f, .443f);
                WindAngle = new Vector3(42, -15, 23);
                SetCentre(new Vector3(43, 56, -6), blade, .802f);
                End = new Vector3(.117f, -.154f, .472f);
                EndAngle = new Vector3(57, 78, -6);
                Rebound.x = -.063f;
                return;
            }

            Wind = new Vector3(.288f, -.126f, .391f);
            WindAngle = new Vector3(43, -4, -15);
            SetCentre(new Vector3(56, -56, -21), blade, .851f);
            End = new Vector3(-.194f, -.141f, .451f);
            EndAngle = new Vector3(77, -86, -27);
        }

        private void SetChop(bool isHeavy, bool isReverse)
        {
            var edge = new Vector3(0, .299f, .173f);
            Rebound = new Vector3(.063f, .063f, -.104f);

            if (isHeavy)
            {
                Wind = new Vector3(.229f, -.014f, .451f);
                WindAngle = new Vector3(-3, -18, 3);
                SetCentre(new Vector3(45, -15, 6), edge, .903f);
                End = new Vector3(.069f, -.203f, .556f);
                EndAngle = new Vector3(86, -17, 15);
                Support = new Vector3(0, -.113f, -.012f);
                return;
            }

            if (isReverse)
            {
                Wind = new Vector3(-.211f, -.15f, .461f);
                WindAngle = new Vector3(16, 2, 19);
                SetCentre(new Vector3(32, 54, 2), edge, .819f);
                End = new Vector3(.141f, -.152f, .524f);
                EndAngle = new Vector3(54, 73, 1);
                Rebound.x = -.065f;
                return;
            }

            Wind = new Vector3(.298f, -.083f, .412f);
            WindAngle = new Vector3(9, -2, -16);
            SetCentre(new Vector3(36, -37, -11), edge, .848f);
            End = new Vector3(-.184f, -.136f, .49f);
            EndAngle = new Vector3(68, -79, -16);
        }

        private void SetSweep(bool isHeavy, bool isReverse)
        {
            var elbow = new Vector3(0, .513f, .067f);
            Rebound = new Vector3(.097f, .033f, -.119f);

            if (isHeavy)
            {
                Wind = new Vector3(.247f, -.132f, .461f);
                WindAngle = new Vector3(26, -5, 1);
                SetCentre(new Vector3(66, -22, 3), elbow, 1.059f);
                End = new Vector3(-.169f, -.154f, .509f);
                EndAngle = new Vector3(78, -53, -3);
                Support = new Vector3(0, .123f, 0);
                return;
            }

            if (isReverse)
            {
                Wind = new Vector3(-.213f, -.177f, .474f);
                WindAngle = new Vector3(37, 9, 20);
                SetCentre(new Vector3(59, 39, 5), elbow, .994f);
                End = new Vector3(.104f, -.151f, .524f);
                EndAngle = new Vector3(69, 61, 11);
                Rebound.x = -.086f;
                return;
            }

            Wind = new Vector3(.316f, -.13f, .442f);
            WindAngle = new Vector3(36, -13, -17);
            SetCentre(new Vector3(62, -37, -14), elbow, .992f);
            End = new Vector3(-.254f, -.117f, .49f);
            EndAngle = new Vector3(71, -82, -11);
        }

        private void SetCentre(Vector3 rotation, Vector3 contact, float depth)
        {
            ImpactAngle = rotation;
            Impact = Vector3.forward * depth - Quaternion.Euler(rotation) * contact;
        }
    }
}
