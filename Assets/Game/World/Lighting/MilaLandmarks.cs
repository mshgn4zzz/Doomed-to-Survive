using UnityEngine;

namespace Landing.World
{
    public class MilaLandmarks
    {
        public Vector4 GetForeground(string pose)
        {
            switch (pose)
            {
                case "GetGrip":
                    return new Vector4(98, 362, 22, 27);

                case "StudyGrip":
                    return new Vector4(32, 244, 22, 26);

                case "FakeShot":
                    return new Vector4(102, 264, 21, 24);

                case "Grin":
                    return new Vector4(95, 378, 20, 26);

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

                case "LowFront":
                    return new Vector4(141.1f, 193.1f, 198, 193.6f);

                case "LeanIn":
                    return new Vector4(132, 176, 184, 174);

                case "TakeHold":
                    return new Vector4(143, 176, 196, 175);

                case "LiftUp":
                    return new Vector4(140, 173, 193, 171);

                case "ReleaseGrip":
                    return new Vector4(131, 171, 184, 171);

                case "AskForHelp":
                    return new Vector4(154, 172, 205, 168);

                case "CatchHold":
                    return new Vector4(149, 171, 200, 171);

                case "RiseUp":
                    return new Vector4(147, 173, 199, 172);

                case "GetBalance":
                    return new Vector4(127, 169, 179, 169);

                case "HoldOn":
                    return new Vector4(177, 183, 232, 182);

                case "RiseToKnee":
                    return new Vector4(148, 182, 202, 182);

                case "StepThrough":
                    return new Vector4(153, 180, 208, 180);

                case "BraceFoot":
                    return new Vector4(161, 194, 217, 193);

                case "ShiftWeight":
                    return new Vector4(167, 186, 226, 186);

                case "PushAhead":
                    return new Vector4(163, 186, 222, 186);

                case "AcceptSmall":
                    return new Vector4(117, 163, 161, 163);

                case "WeighSmall":
                    return new Vector4(109, 171, 150, 171);

                case "InspectSmall":
                    return new Vector4(106, 174, 146, 176);

                case "ApproveSmall":
                    return new Vector4(156, 156, 156, 156);

                case "OfferBoth":
                    return new Vector4(117, 165, 160, 165);

                case "HeavyLoad":
                    return new Vector4(115, 158, 158, 158);

                case "CountLoad":
                    return new Vector4(110, 167, 153, 167);

                case "LevelStock":
                    return new Vector4(117, 165, 160, 165);

                case "TiltStock":
                    return new Vector4(121, 170, 163, 162);

                case "SightStock":
                    return new Vector4(107, 170, 107, 170);

                case "TeaseStock":
                    return new Vector4(149, 155, 149, 155);

                case "SortSmall":
                    return new Vector4(119, 166, 161, 166);

                case "PickSmall":
                    return new Vector4(115, 171, 157, 171);

                case "TasteSmall":
                    return new Vector4(109, 165, 151, 165);

                case "PourReady":
                    return new Vector4(120, 166, 162, 166);

                case "PourTilt":
                    return new Vector4(117, 165, 160, 165);

                case "PourWatch":
                    return new Vector4(115, 165, 158, 165);

                case "PourCheck":
                    return new Vector4(111, 164, 153, 164);

                case "SpotFind":
                    return new Vector4(297, 224, 345, 228);

                case "ReachFind":
                    return new Vector4(314, 241, 357, 248);

                case "GripFind":
                    return new Vector4(308, 258, 356, 262);

                case "CheckFind":
                    return new Vector4(271, 219, 323, 220);

                case "SpotShelf":
                    return new Vector4(142, 139, 174, 138);

                case "ReachShelf":
                    return new Vector4(201, 153, 230, 153);

                case "HighShelf":
                    return new Vector4(190, 142, 190, 142);

                case "CheckShelf":
                    return new Vector4(129, 151, 168, 151);

                case "GetGrip":
                    return new Vector4(116, 160, 163, 160);

                case "StudyGrip":
                    return new Vector4(126, 169, 167, 169);

                case "FakeShot":
                    return new Vector4(116, 166, 116, 166);

                case "ListenClose":
                    return new Vector4(119, 163, 168, 158);

                case "Troubled":
                    return new Vector4(124, 164, 168, 167);

                case "CrossArms":
                    return new Vector4(115, 167, 167, 165);

                case "RailLean1":
                    return new Vector4(177, 138, 177, 138);

                case "RailLean2":
                    return new Vector4(160, 143, 160, 143);

                case "RailLean3":
                    return new Vector4(165, 147, 165, 147);

                case "RailLean4":
                    return new Vector4(168, 146, 168, 146);

                case "RailListen":
                    return new Vector4(152, 135, 152, 135);

                case "RailExhale":
                    return new Vector4(152, 139, 152, 139);

                case "RailWarn":
                    return new Vector4(155, 138, 155, 138);

                case "RailChat":
                    return new Vector4(152, 134, 152, 134);

                case "RailAlarm":
                    return new Vector4(154, 136, 154, 136);

                case "RailLift":
                    return new Vector4(148, 145, 148, 145);

                case "RailLight":
                    return new Vector4(144, 151, 144, 151);

                case "RailRest":
                    return new Vector4(144, 150, 144, 150);

                case "Care":
                    return new Vector4(155.1f, 164.7f, 203.8f, 159.5f);

                case "Alarm":
                    return new Vector4(84, 95, 111.6f, 99);

                default:
                    return Vector4.zero;
            }
        }
    }
}
