using System;
using UnityEngine;

namespace Landing.World
{
    public class InkStrideParts : IDisposable
    {
        public InkStrideParts(ArtLibrary art)
        {
            Sprite source = art.Get("Idle");
            float width = source.rect.width * InkScissors.Height / source.rect.height;
            Left = Cut(source, "LeftLeg", .5f * width, width, 246, 500);
            Right = Cut(source, "RightLeg", 0, .5f * width, 246, 500);
            Belt = Cut(source, "Lining", 18, width - 18, 216, 278);
        }

        public Sprite Left { get; }
        public Sprite Right { get; }
        public Sprite Belt { get; }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Left);
            UnityEngine.Object.Destroy(Right);
            UnityEngine.Object.Destroy(Belt);
        }

        public Vector4 GetGrid(Sprite part)
        {
            Rect rect = part.rect;
            return new Vector4(rect.x / part.texture.width, rect.y / part.texture.height,
                part.texture.width / rect.width, part.texture.height / rect.height);
        }

        private Sprite Cut(Sprite source, string slot, float x, float end, int top, int bottom)
        {
            var pivot = new Vector2((x + end) * .5f, top);
            var border = new[] { new Vector2(x, top), new Vector2(end, top), new Vector2(end, bottom),
                new Vector2(x, bottom) };
            var strips = new InkPieceMesh(new InkSection(slot, pivot, border));
            for (int row = top; row < bottom; row += 6)
            {
                strips.AddStrip(Vector2.one * x, Vector2.one * end, row, Mathf.Min(row + 6, bottom), 0);
            }

            return strips.Create(source, end).Drawing;
        }
    }
}
