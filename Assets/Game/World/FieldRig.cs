using UnityEngine;

namespace Landing.World
{
    public class FieldRig
    {
        public const int PlayerLayer = 8;
        public const int MonsterLayer = 9;
        public const int PartnerLayer = 10;
        public const int LootLayer = 11;
        public const int TargetLayer = 12;
        public const int ModelLayer = 30;
        public const int BuildingMask = 1;
        public const int ShootingMask = BuildingMask | 1 << MonsterLayer | 1 << TargetLayer;
        public const int UseMask = BuildingMask | 1 << PartnerLayer | 1 << LootLayer;
        public const int HostileMask = BuildingMask | 1 << PlayerLayer | 1 << PartnerLayer;

        public FieldRig(Camera camera, Color outline)
        {
            Camera = camera;
            Outline = outline;
            Camera.cullingMask &= ~(1 << ModelLayer);
            Camera.nearClipPlane = .035f;
            Camera.farClipPlane = 220;
        }

        public Camera Camera { get; }
        public Color Outline { get; }
        public Vector3 Spawn { get; } = new Vector3(0, .04f, -8.8f);
        public Vector3 Exit { get; } = new Vector3(0, .04f, -13.49f);
        public Vector3 PartnerSpawn { get; } = new Vector3(-1.85f, .08f, -5.24f);
        public Vector3 ButcherSpawn { get; } = new Vector3(-1.84f, .05f, 5.34f);
        public Vector3 WeaverSpawn { get; } = new Vector3(2.42f, .05f, 7.24f);
    }
}
