using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class InkPieceMesh
    {
        private const float Step = 12f;
        private const float ShoeStep = 2.5f;
        private readonly List<Vector2> _vertices = new List<Vector2>();
        private readonly List<ushort> _triangles = new List<ushort>();
        private readonly InkSection _section;
        private Vector2 _lower = Vector2.positiveInfinity;
        private Vector2 _upper = Vector2.negativeInfinity;

        public InkPieceMesh(InkSection section)
        {
            _section = section;
        }

        public void AddStrip(Vector2 left, Vector2 right, float top, float bottom, float overlap)
        {
            float extent = Mathf.Max(right.x - left.x, right.y - left.y);
            if (extent <= .001f)
            {
                return;
            }

            float stride = Step;
            if (top > InkScissors.Height * .78f || _section.Name == "Offhand")
            {
                stride = ShoeStep;
            }

            int count = Mathf.CeilToInt(extent / stride);
            int start = _vertices.Count;
            if (start + (count + 1) * 2 > ushort.MaxValue)
            {
                throw new InvalidOperationException("Too many sprite vertices for " + _section.Name);
            }

            left -= Vector2.one * overlap;
            right += Vector2.one * overlap;
            for (int i = 0; i <= count; i++)
            {
                Vector2 pair = Vector2.Lerp(left, right, (float)i / count);
                AddPoint(pair.x, top - overlap);
                AddPoint(pair.y, bottom + overlap);
                if (i > 0)
                {
                    int first = start + (i - 1) * 2;
                    _triangles.Add((ushort)first);
                    _triangles.Add((ushort)(first + 1));
                    _triangles.Add((ushort)(first + 2));
                    _triangles.Add((ushort)(first + 1));
                    _triangles.Add((ushort)(first + 3));
                    _triangles.Add((ushort)(first + 2));
                }
            }
        }

        public InkPiece Create(Sprite source, float width)
        {
            if (_vertices.Count == 0)
            {
                throw new InvalidOperationException("Empty sprite " + source.name + "/" + _section.Name);
            }

            Rect sheet = source.rect;
            float scale = sheet.height / InkScissors.Height;
            Vector2 min = new Vector2(Mathf.Floor(_lower.x * scale), Mathf.Floor(_lower.y * scale));
            Vector2 max = new Vector2(Mathf.Ceil(_upper.x * scale), Mathf.Ceil(_upper.y * scale));
            min = Vector2.Max(Vector2.zero, min);
            max = Vector2.Min(sheet.size, max);
            var area = new Rect(sheet.position + min, max - min);
            Vector2 joint = _section.GetCentre(width);
            joint.y = InkScissors.Height - joint.y;
            joint = Vector2.Max(min, Vector2.Min(max, joint * scale));
            var pivot = new Vector2((joint.x - min.x) / area.width, (joint.y - min.y) / area.height);
            Sprite sprite = Sprite.Create(source.texture, area, pivot, source.pixelsPerUnit, 0,
                SpriteMeshType.FullRect);
            sprite.name = source.name + " • " + _section.Name;

            for (int i = 0; i < _vertices.Count; i++)
            {
                Vector2 point = _vertices[i] * scale - min;
                _vertices[i] = Vector2.Max(Vector2.zero, Vector2.Min(area.size, point));
            }

            sprite.OverrideGeometry(_vertices.ToArray(), _triangles.ToArray());
            Vector2 offset = (min + sprite.pivot - source.pivot) / source.pixelsPerUnit;
            if (_section.Name == "Far sleeve")
            {
                Vector2 sleeve = _section.GetCentre(width);
                sleeve.y = InkScissors.Height - sleeve.y;
                offset = (sleeve * scale - source.pivot) / source.pixelsPerUnit;
            }

            return new InkPiece(_section.Name, sprite, offset);
        }

        private void AddPoint(float x, float y)
        {
            var point = new Vector2(x, InkScissors.Height - y);
            _vertices.Add(point);
            _lower = Vector2.Min(_lower, point);
            _upper = Vector2.Max(_upper, point);
        }
    }
}
