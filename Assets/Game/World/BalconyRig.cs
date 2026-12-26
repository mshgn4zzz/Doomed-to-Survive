using UnityEngine;

namespace Landing.World
{
    public class BalconyRig
    {
        public BalconyRig(Camera camera, Transform entrance, Transform hinge,
            Transform landing, Transform corridor, Transform monitor)
        {
            Camera = camera;
            Entrance = entrance;
            Hinge = hinge;
            Landing = landing;
            Corridor = corridor;
            Monitor = monitor;
        }

        public Camera Camera { get; }
        public Transform Entrance { get; }
        public Transform Hinge { get; }
        public Transform Landing { get; }
        public Transform Corridor { get; }
        public Transform Monitor { get; }
    }
}
