using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    // Subdivide the original sprite in pixel space. Unity keeps its original
    // pivot, texels and outline. PaperLight bends this grid in world space.
    public sealed class ReliefSheet : IDisposable
    {
        private const int Rows = 96;
        private const int Columns = 48;
        private readonly HashSet<Sprite> _prepared = new HashSet<Sprite>();
        private readonly Dictionary<Sprite, RenderTexture> _maps = new Dictionary<Sprite, RenderTexture>();
        private Material _bake;
        private readonly Vector2[] _points = new Vector2[(Rows + 1) * (Columns + 1)];
        private readonly ushort[] _triangles = new ushort[Rows * Columns * 6];

        public ReliefSheet()
        {
            int at = 0;
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    int i = row * (Columns + 1) + col;
                    _triangles[at++] = (ushort)i;
                    _triangles[at++] = (ushort)(i + Columns + 1);
                    _triangles[at++] = (ushort)(i + 1);
                    _triangles[at++] = (ushort)(i + 1);
                    _triangles[at++] = (ushort)(i + Columns + 1);
                    _triangles[at++] = (ushort)(i + Columns + 2);
                }
            }
        }

        public void Prepare(Sprite frame)
        {
            if (!_prepared.Add(frame))
            {
                return;
            }

            Vector2 size = frame.rect.size;
            for (int row = 0; row <= Rows; row++)
            {
                for (int col = 0; col <= Columns; col++)
                {
                    _points[row * (Columns + 1) + col] = new Vector2(size.x * col / Columns, size.y * row / Rows);
                }
            }

            frame.OverrideGeometry(_points, _triangles);
        }

        // Compute once per drawing, including both mirrored views. Keep the source
        // atlas on the GPU and share the surface between all instances of Mila.
        public RenderTexture Surface(Sprite frame, Vector4 profile)
        {
            if (!_maps.TryGetValue(frame, out RenderTexture map))
            {
                const int Height = 448;
                int width = Mathf.RoundToInt(Height * frame.rect.width / frame.rect.height);
                map = new RenderTexture(width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Mila • " + frame.name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear,
                    useMipMap = true
                };
                _maps.Add(frame, map);
            }

            if (map.IsCreated())
                return map;

            if (_bake == null)
                _bake = new Material(Resources.Load<Shader>("MilaSurface"));

            Rect rect = frame.rect;
            Texture2D sheet = frame.texture;
            _bake.SetVector("_Region", new Vector4(rect.x / sheet.width, rect.y / sheet.height,
                rect.width / sheet.width, rect.height / sheet.height));
            _bake.SetVector("_Profile", profile);
            _bake.SetFloat("_Aspect", rect.width / rect.height);
            _bake.SetFloat("_Pixels", rect.height);
            RenderTexture previous = RenderTexture.active;
            RenderTexture height = RenderTexture.GetTemporary(map.width, map.height, 0,
                RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            height.wrapMode = TextureWrapMode.Clamp;
            try
            {
                Graphics.Blit(sheet, height, _bake, 0);
                Graphics.Blit(height, map, _bake, 1);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(height);
            }

            return map;
        }

        public void Dispose()
        {
            foreach (RenderTexture map in _maps.Values)
            {
                map.Release();
                UnityEngine.Object.Destroy(map);
            }

            _maps.Clear();
            _prepared.Clear();
            UnityEngine.Object.Destroy(_bake);
        }
    }
}
