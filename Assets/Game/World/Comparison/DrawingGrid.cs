using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class DrawingGrid : IDisposable
    {
        private readonly Dictionary<string, Vector4> _rects = new Dictionary<string, Vector4>();

        public DrawingGrid(string file, string signature, TextureFormat format)
        {
            int stride = 4;
            if (format == TextureFormat.RG16)
            {
                stride = 2;
            }
            else if (format != TextureFormat.RGBA32)
            {
                throw new ArgumentOutOfRangeException(nameof(format));
            }

            var data = Resources.Load<TextAsset>("Paper/" + file);

            if (data == null)
            {
                throw new InvalidDataException("Missing drawing grid " + file);
            }

            using var stream = new MemoryStream(data.bytes, false);
            using var reader = new BinaryReader(stream);

            if (new string(reader.ReadChars(4)) != signature)
            {
                throw new InvalidDataException("Unsupported drawing grid version for " + file);
            }

            int columns = reader.ReadUInt16();
            int rows = reader.ReadUInt16();
            int perRow = reader.ReadUInt16();
            int count = reader.ReadUInt16();

            if (columns < 2 || rows < 2 || count < 1 || perRow < 1 || count % perRow != 0)
            {
                throw new InvalidDataException("Invalid control point layout in " + file);
            }

            int w = columns * perRow;
            int h = rows * (count / perRow);

            for (int i = 0; i < count; i++)
            {
                string name = reader.ReadString();
                float left = columns * (i % perRow) + .5f;
                float bottom = rows * (i / perRow) + .5f;
                _rects.Add(name, new Vector4(left / w, bottom / h, (columns - 1f) / w, (rows - 1f) / h));
            }

            if (stream.Length - stream.Position != (long)w * h * stride)
            {
                throw new InvalidDataException("Incomplete drawing grid " + file);
            }

            Grid = new Texture2D(w, h, format, false, true)
            {
                name = "Mila • " + file,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Grid.LoadRawTextureData(reader.ReadBytes(w * h * stride));
            Grid.Apply(false, true);
        }

        public Texture2D Grid { get; }
        public int Count => _rects.Count;

        public Vector4 GetRect(string name)
        {
            if (_rects.TryGetValue(name, out Vector4 rect))
            {
                return rect;
            }

            return Vector4.zero;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Grid);
        }
    }
}
