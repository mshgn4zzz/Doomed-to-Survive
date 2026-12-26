using UnityEngine;

namespace Landing.World
{
    public struct NoiseTrace
    {
        public Vector3 Point;
        public float Radius;

        public NoiseTrace(Vector3 point, float radius)
        {
            Point = point;
            Radius = radius;
        }
    }
}
