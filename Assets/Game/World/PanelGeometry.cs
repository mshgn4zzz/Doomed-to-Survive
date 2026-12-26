using UnityEngine;

namespace Landing.World
{
    public class PanelGeometry
    {
        public const float Width = 3.02f;
        public const float Height = 3.16f;
        public const float Depth = .265f;

        public PanelGeometry(StructureLibrary structures)
        {
            Mesh = structures.Load("Reform");
            Surface = structures.Plain;
        }

        public Mesh Mesh { get; }
        public Material Surface { get; }
    }
}
