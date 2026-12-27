using System.Collections.Generic;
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
        public const int ChartLayer = 29;
        public const int ModelLayer = 30;
        public const int BuildingMask = 1;
        public const int ShootingMask = BuildingMask | 1 << TargetLayer;
        public const int UseMask = BuildingMask | 1 << PartnerLayer | 1 << LootLayer;

        public FieldRig(Camera camera, Color outline, IReadOnlyList<StairLight> switches,
            IReadOnlyList<EncounterArea> areas)
        {
            if (switches == null)
            {
                throw new MissingReferenceException("Add the light controls to the scene configuration.");
            }

            Areas = areas;
            Breakers = switches;
            Camera = camera;
            Outline = outline;
            Camera.cullingMask &= ~(1 << ModelLayer | 1 << ChartLayer);
            Camera.nearClipPlane = .035f;
            Camera.farClipPlane = 220;
        }

        public Camera Camera { get; }
        public IReadOnlyList<StairLight> Breakers { get; }
        public IReadOnlyList<EncounterArea> Areas { get; }
        public Color Outline { get; }
        public Vector3 Spawn { get; } = new Vector3(0, .04f, -8.8f);
        public Vector3 Exit { get; } = new Vector3(0, .04f, -13.49f);
        public Vector3 PartnerSpawn { get; } = new Vector3(-1.85f, .08f, -5.24f);
        public Vector3 PorterSpawn { get; } = new Vector3(-1.84f, .05f, 5.34f);
        public Vector3 AnnouncerSpawn { get; } = new Vector3(2.42f, .05f, 7.24f);

        public EncounterArea FindArea(Vector3 position)
        {
            if (Areas != null)
            {
                foreach (EncounterArea area in Areas)
                {
                    if (area.Contains(position))
                    {
                        return area;
                    }
                }
            }

            return null;
        }
    }
}
