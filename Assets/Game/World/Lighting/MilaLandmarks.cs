using UnityEngine;

namespace Landing.World
{
    public class MilaLandmarks
    {
        public Vector4 GetFocus(string pose)
        {
            switch (pose)
            {
                case "Front1":
                    return new Vector4(80.3f, 106, 7.63f, 0);

                case "Front2":
                    return new Vector4(100.5f, 105.6f, 7.5f, 0);

                case "Front3":
                    return new Vector4(96.2f, 105.2f, 7.6f, 0);

                case "Front4":
                    return new Vector4(84.4f, 106, 7.55f, 0);

                case "Near1":
                    return new Vector4(147.1f, 110, 6.65f, 0);

                case "Near2":
                    return new Vector4(102.6f, 109.8f, 6.74f, 0);

                case "Near3":
                    return new Vector4(341.8f, 213.2f, 13.61f, 0);

                case "Near4":
                    return new Vector4(92.3f, 109.7f, 6.66f, 0);

                case "Walk1":
                    return new Vector4(242, 165.4f, 9, 1);

                case "Walk2":
                    return new Vector4(167.8f, 162, 9, 1);

                case "Walk3":
                    return new Vector4(251.4f, 164, 9.3f, 1);

                case "Walk4":
                    return new Vector4(147, 164.5f, 9, 1);

                case "Ready":
                    return new Vector4(192, 191.5f, 12.2f, 0);

                case "AimSide":
                case "AimRifleSide":
                    return new Vector4(151, 168, 9.2f, 1);

                case "AimFar":
                case "AimRifleFar":
                    return new Vector4(180, 161, 8.4f, 1);

                case "PistolNear":
                    return new Vector4(83.4f, 95.7f, 6.18f, 0);

                case "RifleNear":
                    return new Vector4(83.4f, 97.7f, 6.18f, 0);

                case "PistolSide":
                    return new Vector4(87.9f, 95.5f, 5.84f, 1);

                case "RifleSide":
                    return new Vector4(87.3f, 94.7f, 5.84f, 1);

                case "WatchRifle":
                    return new Vector4(95.6f, 110.6f, 6.31f, 0);

                case "Push":
                    return new Vector4(244.2f, 131.8f, 9.02f, 0);

                case "Give":
                    return new Vector4(85.1f, 111.8f, 7.14f, 0);

                case "PrepareAid":
                    return new Vector4(107.3f, 131.8f, 8.32f, 0);

                case "OfferAid":
                    return new Vector4(143.8f, 152.9f, 8.62f, 0);

                case "Bind":
                    return new Vector4(148.2f, 169.6f, 9.16f, 0);

                case "Idle":
                    return new Vector4(149.5f, 182.3f, 12.5f, 0);

                case "Turn30":
                    return new Vector4(128.7f, 148, 10.1f, 0);

                case "Turn60":
                    return new Vector4(135.4f, 146, 10.1f, 1);

                case "Side":
                    return new Vector4(174, 182, 11.6f, 1);

                default:
                    return Vector4.zero;
            }
        }

        public Vector4 GetPupils(string pose)
        {
            switch (pose)
            {
                case "Front1":
                    return new Vector4(65.4f, 88.3f, 95.1f, 88.3f);

                case "Front2":
                    return new Vector4(85.8f, 87.6f, 114, 87.6f);

                case "Front3":
                    return new Vector4(82, 87.8f, 110.8f, 87.8f);

                case "Front4":
                    return new Vector4(70.2f, 87.4f, 99, 87.4f);

                case "Near1":
                    return new Vector4(131, 92.9f, 158.4f, 92.9f);

                case "Near2":
                    return new Vector4(86.6f, 92, 113, 92);

                case "Near3":
                    return new Vector4(309, 179, 362.1f, 178.1f);

                case "Near4":
                    return new Vector4(75, 92.1f, 103, 92);

                case "Walk1":
                    return new Vector4(242.1f, 141.2f, 242.1f, 141.2f);

                case "Walk2":
                    return new Vector4(167, 139.5f, 167, 139.5f);

                case "Walk3":
                    return new Vector4(251, 138.6f, 251, 138.6f);

                case "Walk4":
                    return new Vector4(147.5f, 140, 147.5f, 140);

                case "Idle":
                    return new Vector4(124.3f, 153.7f, 172.6f, 153.6f);

                case "Smile":
                    return new Vector4(127, 151.8f, 174, 151.7f);

                case "Hi":
                    return new Vector4(132.4f, 153, 179.8f, 153);

                case "Draw":
                    return new Vector4(110.4f, 154, 157, 154);

                case "Turn30":
                    return new Vector4(108.3f, 124.5f, 145.2f, 124.9f);

                case "Turn60":
                    return new Vector4(130.7f, 124, 130.7f, 124);

                case "Side":
                    return new Vector4(172.7f, 155, 172.7f, 155);

                case "Ready":
                    return new Vector4(168.5f, 157.4f, 215.3f, 157.4f);

                case "WatchRifle":
                    return new Vector4(84, 93, 108, 93);

                case "AimFront":
                    return new Vector4(115.7f, 134f, 157f, 134f);

                case "AimRifleFront":
                    return new Vector4(118, 135, 159, 135);

                case "AimSide":
                    return new Vector4(145, 135, 145, 135);

                case "AimRifleSide":
                    return new Vector4(147, 136, 147, 136);

                case "AimFar":
                    return new Vector4(179, 136, 179, 136);

                case "AimRifleFar":
                    return new Vector4(182, 136, 182, 136);

                case "PistolNear":
                    return new Vector4(72.5f, 80.4f, 93.6f, 80.1f);

                case "RifleNear":
                    return new Vector4(72.5f, 82.4f, 93.6f, 82.3f);

                case "PistolSide":
                    return new Vector4(84.4f, 79.4f, 84.4f, 79.4f);

                case "RifleSide":
                    return new Vector4(83.6f, 78.9f, 83.6f, 78.9f);

                case "Push":
                    return new Vector4(236.1f, 107.6f, 258.8f, 107.6f);

                case "Give":
                    return new Vector4(68.9f, 95.7f, 96.6f, 94.5f);

                case "PrepareAid":
                    return new Vector4(91.4f, 111.8f, 123.1f, 109.9f);

                case "OfferAid":
                    return new Vector4(124, 127.9f, 161.2f, 124.8f);

                case "Bind":
                    return new Vector4(130.2f, 147.1f, 169f, 145.7f);

                case "Perch":
                    return new Vector4(119, 112.5f, 152, 107.5f);

                case "Inhale":
                    return new Vector4(93, 107, 126, 107);

                case "LowFront":
                    return new Vector4(141.1f, 193.1f, 198, 193.6f);

                case "Care":
                    return new Vector4(155.1f, 164.7f, 203.8f, 159.5f);

                case "Wonder":
                    return new Vector4(127, 109, 158, 102);

                case "Startle":
                    return new Vector4(134, 100, 166, 100);

                case "Alarm":
                    return new Vector4(84, 95, 111.6f, 99);

                default:
                    return Vector4.zero;
            }
        }

        public Vector4 GetCollar(Sprite sprite, string pose)
        {
            switch (pose)
            {
                case "BraceFront":
                    return LocateCollar(sprite, 106, 130, .97f);

                case "BraceNear":
                    return LocateCollar(sprite, 129, 133, .984f);

                case "BraceSide":
                    return LocateCollar(sprite, 93, 132, .992f);

                case "BraceFar":
                    return LocateCollar(sprite, 116, 132, .987f);

                case "BraceBack":
                    return LocateCollar(sprite, 106, 132, .955f);

                case "BraceRifleFront":
                    return LocateCollar(sprite, 105, 131, .896f);

                case "BraceRifleNear":
                    return LocateCollar(sprite, 126, 132, .923f);

                case "BraceRifleSide":
                    return LocateCollar(sprite, 118, 133, .962f);

                case "BraceRifleFar":
                    return LocateCollar(sprite, 128, 132, .955f);

                case "BraceRifleBack":
                    return LocateCollar(sprite, 102, 132, .898f);

                case "ReloadFront":
                    return LocateCollar(sprite, 95, 127, .99f);

                case "ReloadSide":
                    return LocateCollar(sprite, 66, 126, .988f);

                case "ReloadFar":
                    return LocateCollar(sprite, 86, 126, 1.015f);

                case "ReloadBack":
                    return LocateCollar(sprite, 93, 128, .967f);

                case "ReloadRifleFront":
                    return LocateCollar(sprite, 93, 129, .958f);

                case "ReloadRifleSide":
                    return LocateCollar(sprite, 68, 127, .966f);

                case "ReloadRifleFar":
                    return LocateCollar(sprite, 86, 127, .997f);

                case "ReloadRifleBack":
                    return LocateCollar(sprite, 94, 128, .917f);

                case "AimFront":
                    return LocateCollar(sprite, 96, 123, .98f);

                case "AimRifleFront":
                    return LocateCollar(sprite, 96, 123, .954f);

                case "PistolNear":
                case "RifleNear":
                    return LocateCollar(sprite, 74, 124, 1.058f);

                case "PistolSide":
                case "RifleSide":
                    return LocateCollar(sprite, 64, 124, 1.078f);

                case "PistolFar":
                case "RifleFar":
                    return LocateCollar(sprite, 63, 121, 1.076f);

                case "AimFar":
                    return LocateCollar(sprite, 92, 123, 1.037f);

                case "AimBack":
                    return LocateCollar(sprite, 92, 128, .968f);

                case "AimRifleBack":
                    return LocateCollar(sprite, 94, 128, .915f);

                case "RunFront1":
                    return LocateCollar(sprite, 112, 138, .953f);

                case "RunFront2":
                    return LocateCollar(sprite, 102, 144, .968f);

                case "RunFront3":
                    return LocateCollar(sprite, 99, 140, .930f);

                case "RunFront4":
                    return LocateCollar(sprite, 122, 136, .968f);

                case "RunNear1":
                    return LocateCollar(sprite, 200, 156, .878f);

                case "RunNear2":
                    return LocateCollar(sprite, 183, 162, .924f);

                case "RunNear3":
                    return LocateCollar(sprite, 248, 160, .880f);

                case "RunNear4":
                    return LocateCollar(sprite, 197, 149, .927f);

                case "Sprint1":
                    return LocateCollar(sprite, 222, 154, .916f);

                case "Sprint3":
                    return LocateCollar(sprite, 250, 150, .931f);

                case "RunFar1":
                    return LocateCollar(sprite, 208, 164, .836f);

                case "Sprint4":
                    return LocateCollar(sprite, 178, 150, .962f);

                case "RunBack1":
                    return LocateCollar(sprite, 103, 129, 1.019f);

                case "RunBack2":
                    return LocateCollar(sprite, 112, 130, .979f);

                case "Blink":
                    return LocateCollar(sprite, 83, 123, .927f);

                case "Reload":
                    return LocateCollar(sprite, 88, 128, .933f);

                case "Uncap":
                    return LocateCollar(sprite, 88, 136, .955f);

                case "Raise":
                    return LocateCollar(sprite, 79, 136, .945f);

                case "Swallow":
                    return LocateCollar(sprite, 92, 130, .874f);

                case "StewOpen":
                    return LocateCollar(sprite, 89, 134, .905f);

                case "StewScoop":
                    return LocateCollar(sprite, 91, 134, .894f);

                case "StewEat":
                    return LocateCollar(sprite, 91, 133, .908f);

                case "MilkOpen":
                    return LocateCollar(sprite, 84, 126, .909f);

                case "MilkRaise":
                    return LocateCollar(sprite, 74, 134, .906f);

                case "MilkTaste":
                    return LocateCollar(sprite, 91, 133, .895f);

                case "CheckPills":
                    return LocateCollar(sprite, 92, 136, .959f);

                case "Dispense":
                    return LocateCollar(sprite, 88, 137, .948f);

                case "Dose":
                    return LocateCollar(sprite, 83, 136, .917f);

                case "PrepareAid":
                    return LocateCollar(sprite, 90, 131, .923f);

                case "OfferAid":
                    return LocateCollar(sprite, 121, 155, .849f);

                case "Bind":
                    return LocateCollar(sprite, 131, 167, .844f);

                case "Push":
                    return LocateCollar(sprite, 201, 135, .908f);

                default:
                    return Vector4.zero;
            }
        }

        private Vector4 LocateCollar(Sprite sprite, float x, float y, float scale)
        {
            float centre = x / 500 - sprite.pivot.x / sprite.pixelsPerUnit;
            float neck = 1 - y / 500;
            return new Vector4(centre, neck, scale - 1, neck - .097f);
        }
    }
}
