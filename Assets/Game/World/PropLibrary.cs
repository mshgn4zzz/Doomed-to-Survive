using System;
using System.Collections.Generic;
using System.IO;
using Landing.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class PropLibrary : IDisposable
    {
        private readonly Dictionary<string, Mesh> _pieces = new Dictionary<string, Mesh>();
        private readonly Material _world;
        private readonly Material _foreground;
        private readonly Material _passing;
        private readonly Material _selected;

        public PropLibrary(Color outline, params string[] sources)
        {
            Shader shader = Resources.Load<Shader>("Paper/Etching");

            if (shader == null)
            {
                throw new InvalidDataException("Missing prop shader.");
            }

            _world = CreateMaterial(shader, .00195f, 0, new Color(.095f, .05f, .095f));
            _foreground = CreateMaterial(shader, .00118f, 1, new Color(.086f, .048f, .086f));
            _passing = CreateMaterial(shader, .0011f, 2, new Color(.084f, .046f, .078f));
            _selected = CreateMaterial(shader, .0064f, 0, outline);

            foreach (string source in sources)
            {
                LoadPieces(source);
            }
        }

        public Material World => _world;
        public Material Passing => _passing;
        public Material Selected => _selected;

        public Transform Build(WeaponId id, Transform parent, int layer, bool isHand)
        {
            string prefix = id.ToString();
            var pivot = new GameObject(prefix).transform;
            pivot.SetParent(parent, false);

            foreach (string key in _pieces.Keys)
            {
                if (key == prefix || key.StartsWith(prefix + ".", StringComparison.Ordinal))
                {
                    Add(key, pivot, layer, isHand);
                }
            }

            return pivot;
        }

        public Transform AddHeld(string key, Transform root)
        {
            Transform model = Add(key, root, FieldRig.PartnerLayer);
            model.GetComponent<MeshRenderer>().sharedMaterial = _passing;
            return model;
        }

        public Transform Add(string key, Transform root, int layer, bool isHand = false)
        {
            return Add(_pieces[key], root, layer, isHand);
        }

        public Transform Add(Mesh mesh, Transform root, int layer, bool isHand)
        {
            var item = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(root, false);
            item.layer = layer;
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _world;

            if (isHand)
            {
                renderer.sharedMaterial = _foreground;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return item.transform;
        }

        public void Expose(float value)
        {
            _foreground.SetFloat("_Exposure", value);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_world);
            UnityEngine.Object.Destroy(_foreground);
            UnityEngine.Object.Destroy(_passing);
            UnityEngine.Object.Destroy(_selected);

            foreach (Mesh mesh in _pieces.Values)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            _pieces.Clear();
        }

        private void LoadPieces(string resource)
        {
            TextAsset data = Resources.Load<TextAsset>(resource);

            if (data == null)
            {
                throw new InvalidDataException($"Missing model bank {resource}.");
            }

            using var reader = new BinaryReader(new MemoryStream(data.bytes));

            if (new string(reader.ReadChars(4)) != "L9PM")
            {
                throw new InvalidDataException("Unknown prop mesh format.");
            }

            int count = reader.ReadInt32();

            for (int i = 0; i < count; i++)
            {
                Mesh mesh = ReadMesh(reader);
                _pieces.Add(mesh.name, mesh);
            }
        }

        private Material CreateMaterial(Shader shader, float weight, float hand, Color ink)
        {
            var result = new Material(shader);
            result.SetColor("_Outline", ink);
            result.SetFloat("_Weight", weight);
            result.SetFloat("_IsHand", hand);
            return result;
        }

        private Mesh ReadMesh(BinaryReader reader)
        {
            string key = reader.ReadString();
            int count = reader.ReadInt32();
            int indices = reader.ReadInt32();
            var normals = new Vector3[count];
            var vertices = new Vector3[count];
            var colors = new Color32[count];
            var corners = new int[indices];

            for (int i = 0; i < count; i++)
            {
                vertices[i] = ReadPoint(reader);
                normals[i] = ReadPoint(reader);
                colors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            }

            for (int i = 0; i < indices; i++)
            {
                corners[i] = reader.ReadUInt16();
            }

            var mesh = new Mesh
            {
                name = key,
                vertices = vertices,
                normals = normals,
                colors32 = colors,
                triangles = corners
            };

            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private Vector3 ReadPoint(BinaryReader reader)
        {
            return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }
    }
}
