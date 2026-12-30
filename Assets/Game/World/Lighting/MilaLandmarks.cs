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
    }
}
