using UnityEngine;

namespace Landing.World
{
    public struct NoiseTrace
    {
        public Vector3 Point;
        public float Radius;
        public bool IsLure;

        public NoiseTrace(Vector3 point, float radius, bool isLure = false)
        {
            Point = point;
            Radius = radius;
            IsLure = isLure;
        }
    }
}
