using UnityEngine;

namespace Landing.World
{
    public readonly struct InkSwing
    {
        public InkSwing(string source, float turn, Vector2 joint = default)
        {
            Source = source;
            Turn = turn;
            Adjustment = new Vector2(joint.x, -joint.y) / MilaHems.GuideHeight;
        }

        public string Source { get; }
        public float Turn { get; }
        public Vector2 Adjustment { get; }
    }
}
