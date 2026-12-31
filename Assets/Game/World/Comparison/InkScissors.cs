using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class InkScissors
    {
        public const int Height = 500;
        public const int MaxEdges = 512;
        private const int Band = 5;
        private readonly Vector4[] _edges = new Vector4[MaxEdges];

        public InkPiece[] Cut(Sprite source, IReadOnlyList<InkSection> parts, bool isSeparated)
        {
            float width = source.rect.width * Height / source.rect.height;
            var contours = new SortedSet<int>();
            for (int i = 0; i <= Height; i += Band)
            {
                contours.Add(i);
            }

            var meshes = new InkPieceMesh[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                meshes[i] = new InkPieceMesh(parts[i]);
                foreach (Vector2 point in parts[i].Outline)
                {
                    contours.Add(Mathf.Clamp((int)point.y, 0, Height));
                }
            }

            bool isReload = source.name.StartsWith("Reload", System.StringComparison.Ordinal);
            int previous = 0;
            foreach (int row in contours)
            {
                if (row > previous)
                {
                    CutBand(parts, meshes, previous, row, width, isSeparated, isReload);
                }

                previous = row;
            }

            var sprites = new InkPiece[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                sprites[i] = meshes[i].Create(source, width);
            }

            return sprites;
        }

        private void CutBand(IReadOnlyList<InkSection> parts, InkPieceMesh[] meshes, int top, int end, float width,
            bool isSeparated, bool isReload)
        {
            int count = 0;
            float mid = (top + end) * .5f;
            for (int i = 1; i < parts.Count; i++)
            {
                count = parts[i].GetCrossings(mid, mid - top, 1 << i, _edges, count);
            }

            var limit = new Vector2(width, width);
            Vector2 left = Vector2.zero;
            int mask = 1;
            int last = parts.Count - 1;
            bool isLined = parts[last].Name == "Jersey" || parts[last].Name == "Shoulder";
            for (int i = 0; i <= count; i++)
            {
                Vector2 right = limit;
                if (i < count)
                {
                    Vector4 edge = _edges[i];
                    right = Vector2.Min(limit, Vector2.Max(left, new Vector2(edge.y, edge.z)));
                }

                int index = last;
                if (isLined)
                {
                    if ((mask & (1 << last)) != 0)
                    {
                        meshes[last].AddStrip(left, right, top, end, .025f);
                    }

                    index--;
                }

                while ((mask & (1 << index)) == 0)
                {
                    index--;
                }

                float overlap = 1.37f;
                if (isSeparated)
                {
                    overlap = .027f;
                    if (index == 0 && isLined && parts[1].Name == "Lining")
                    {
                        overlap = .72f;
                    }
                }
                else if (isReload && top >= 129 && end <= 250)
                {
                    overlap = .29f;
                    if (parts[index].Name == "Offhand" || parts[index].Name == "Support")
                    {
                        overlap = .77f;
                    }
                }
                else if (index == 0)
                {
                    overlap = 2.53f;
                }
                else if (parts[index].Name == "Head" || parts[index].Name == "Item")
                {
                    overlap = 1.01f;
                }

                meshes[index].AddStrip(left, right, top, end, overlap);
                left = right;
                if (i < count)
                {
                    mask ^= (int)_edges[i].w;
                }
            }
        }
    }
}
