using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class AttackInk : IDisposable
    {
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public AttackInk(Material signal, string name, Vector3 origin)
        {
            var root = new GameObject(name);
            root.transform.position = origin;
            _mesh = new Mesh { name = name };
            root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = root.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sharedMaterial = signal;
        }

        public void SetPath(Vector3[] vertices, int[] indices)
        {
            _mesh.vertices = vertices;
            _mesh.triangles = indices;
            _mesh.RecalculateBounds();
        }

        public void SetLane(Vector3 side, Vector3 end)
        {
            SetPath(new[] { -side, side, end - side, end + side }, new[] { 0, 2, 1, 1, 2, 3 });
            float length = end.magnitude;
            _mesh.uv = new[]
            {
                new Vector2(-1, 0), new Vector2(1, 0), new Vector2(-1, length), new Vector2(1, length)
            };
        }

        public void Show(float progress, bool isWave)
        {
            float kind = 0;

            if (isWave)
            {
                kind = 1;
            }

            _properties.SetFloat("_Front", progress);
            _properties.SetFloat("_IsWave", kind);
            _renderer.SetPropertyBlock(_properties);
        }

        public void Dispose()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
                UnityEngine.Object.Destroy(_renderer.gameObject);
            }

            if (_mesh != null)
            {
                UnityEngine.Object.Destroy(_mesh);
            }
        }
    }
}
