using UnityEngine;

namespace Landing.World
{
    public class BalconyRig
    {
        public BalconyRig(Camera camera, Transform entrance)
        {
            Camera = camera;
            Entrance = entrance;
        }

        public Camera Camera { get; }
        public Transform Entrance { get; }
    }
}
