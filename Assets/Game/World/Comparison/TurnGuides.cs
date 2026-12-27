using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class TurnGuides : IDisposable
    {
        private readonly Dictionary<string, Vector4> _rects = new Dictionary<string, Vector4>();

        public TurnGuides()
        {
            var data = Resources.Load<TextAsset>("Paper/TurnGuides");

            if (data == null)
            {
                throw new InvalidDataException("Missing turn guides for Mila.");
            }

            using var stream = new MemoryStream(data.bytes, false);
            using var reader = new BinaryReader(stream);

            if (new string(reader.ReadChars(4)) != "ARC1")
            {
                throw new InvalidDataException("Unsupported turn guide version.");
            }

            int columns = reader.ReadUInt16();
            int rows = reader.ReadUInt16();
            int perRow = reader.ReadUInt16();
            int count = reader.ReadUInt16();

            if (columns < 2 || rows < 2 || count < 1 || perRow < 1 || count % perRow != 0)
            {
                throw new InvalidDataException("Invalid control point layout.");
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

            if (stream.Length - stream.Position != (long)w * h * 4)
            {
                throw new InvalidDataException("Incomplete turn guides.");
            }

            Grid = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "Mila • angular correspondence",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Grid.LoadRawTextureData(reader.ReadBytes(w * h * 4));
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
