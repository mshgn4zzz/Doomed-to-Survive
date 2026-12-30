using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class ShadowBank : IDisposable
    {
        private const float Units = 16000;
        private readonly Dictionary<string, long> _positions = new Dictionary<string, long>();
        private readonly Dictionary<string, Mesh> _loaded = new Dictionary<string, Mesh>();
        private readonly BinaryReader _reader;
        private readonly ShadowLegs _limbs = new ShadowLegs();

        public ShadowBank(string label = "Mila")
        {
            Label = label;
            var data = Resources.Load<TextAsset>("Paper/" + label + "Shadows");
            var shader = Resources.Load<Shader>("MilaCaster");

            if (data == null || shader == null)
            {
                throw new InvalidDataException($"Missing shadow volumes or caster shader for {label}.");
            }

            var stream = new MemoryStream(data.bytes, false);
            _reader = new BinaryReader(stream);

            if (new string(_reader.ReadChars(4)) != "UMB1")
            {
                throw new InvalidDataException($"Unsupported shadow data version for {label}.");
            }

            int count = _reader.ReadUInt16();

            for (int i = 0; i < count; i++)
            {
                string key = _reader.ReadString();
                _positions.Add(key, stream.Position);
                int vertices = _reader.ReadUInt16();
                int triangles = _reader.ReadInt32();

                if (vertices < 4 || triangles < 4)
                {
                    throw new InvalidDataException($"Invalid shadow data for {key}.");
                }

                stream.Position += (vertices + (long)triangles) * 6;
            }

            if (stream.Position != stream.Length)
            {
                throw new InvalidDataException($"Incomplete shadow data for {label}.");
            }

            Material = new Material(shader);
        }

        public string Label { get; }
        public Material Material { get; }
        public int Count => _positions.Count;

        public bool Contains(string key)
        {
            return _positions.ContainsKey(key);
        }

        public Mesh Get(string key)
        {
            if (_loaded.TryGetValue(key, out Mesh mesh))
            {
                return mesh;
            }

            _reader.BaseStream.Position = _positions[key];
            int vertices = _reader.ReadUInt16();
            int triangles = _reader.ReadInt32();
            var points = new Vector3[vertices];
            var indices = new int[triangles * 3];

            for (int i = 0; i < vertices; i++)
            {
                points[i] = new Vector3(_reader.ReadInt16(), _reader.ReadInt16(), _reader.ReadInt16()) / Units;
            }

            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = _reader.ReadUInt16();
            }

            mesh = new Mesh
            {
                name = Label + " • shadow • " + key
            };

            if (Label == "Mila" && _limbs.IsMobile(key))
            {
                _limbs.AddTo(mesh, points, indices);
            }
            else
            {
                mesh.vertices = points;
                mesh.triangles = indices;
            }

            mesh.UploadMeshData(true);
            _loaded.Add(key, mesh);
            return mesh;
        }

        public void Dispose()
        {
            _reader.Dispose();

            foreach (Mesh mesh in _loaded.Values)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            _loaded.Clear();
            UnityEngine.Object.Destroy(Material);
        }
    }
}
