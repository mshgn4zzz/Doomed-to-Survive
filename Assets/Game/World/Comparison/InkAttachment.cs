using UnityEngine;

namespace Landing.World
{
    public readonly struct InkAttachment
    {
        public InkAttachment(Sprite art, float x, float y, float angle, float scale)
        {
            Art = art;
            Anchor = new Vector2(x, InkScissors.Height - y);
            Angle = angle;
            Scale = scale;
        }

        public Sprite Art { get; }
        public Vector2 Anchor { get; }
        public float Angle { get; }
        public float Scale { get; }
    }
}
