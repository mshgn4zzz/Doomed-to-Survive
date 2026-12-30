using UnityEngine;

namespace Landing.World
{
    public class InkPiece
    {
        public InkPiece(string name, Sprite drawing, Vector2 offset)
        {
            Name = name;
            Drawing = drawing;
            Offset = offset;
        }

        public string Name { get; }
        public Sprite Drawing { get; }
        public Vector2 Offset { get; }
    }
}
