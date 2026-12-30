using UnityEngine;

namespace Landing.World
{
    public readonly struct MilaPace
    {
        public MilaPace(float length, float drive, float run)
        {
            Length = length;
            Drive = Mathf.Clamp01(drive);
            Run = Mathf.Clamp01(run);
        }

        public float Length { get; }
        public float Drive { get; }
        public float Run { get; }
    }
}
