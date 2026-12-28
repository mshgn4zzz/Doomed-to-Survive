using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class ReliefSheet : IDisposable
    {
        private const int Rows = 96;
        private const int Columns = 48;
        private readonly HashSet<Sprite> _prepared = new HashSet<Sprite>();
        private readonly Dictionary<Sprite, RenderTexture> _maps = new Dictionary<Sprite, RenderTexture>();
        private readonly Vector2[] _points = new Vector2[(Rows + 1) * (Columns + 1)];
        private readonly ushort[] _triangles = new ushort[Rows * Columns * 6];
        private readonly DrawingGrid _forms;
        private readonly string _label;
        private readonly Material _bake;

        public ReliefSheet(string label = "Mila")
        {
            _label = label;
            _forms = new DrawingGrid(label + "Forms", "FRM1", TextureFormat.RG16);
            var bake = Resources.Load<Shader>("MilaSurface");

            if (bake == null || bake.isSupported == false)
            {
                throw new MissingReferenceException("The Mila surface shader is unavailable.");
            }

            _bake = new Material(bake);
            _bake.SetTexture("_Control", _forms.Grid);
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

        public int FormCount => _forms.Count;

        public void Prepare(Sprite frame)
        {
            if (_prepared.Add(frame) == false)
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

        public RenderTexture GetSurface(Sprite frame, Vector4 profile, Vector4 pupils)
        {
            if (_maps.TryGetValue(frame, out RenderTexture map) == false)
            {
                const int Height = 448;
                float scale = Mathf.Min(Height / frame.rect.height, 745f / frame.rect.width);
                int width = Mathf.RoundToInt(scale * frame.rect.width);
                int rows = Mathf.RoundToInt(scale * frame.rect.height);
                map = new RenderTexture(width, rows, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = _label + " • " + frame.name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear,
                    useMipMap = true
                };
                _maps.Add(frame, map);
            }

            if (map.IsCreated())
            {
                return map;
            }

            _bake.SetVector("_ControlRect", _forms.GetRect(frame.name));

            Rect rect = frame.rect;
            Texture2D sheet = frame.texture;
            _bake.SetVector("_Region", new Vector4(rect.x / sheet.width, rect.y / sheet.height,
                rect.width / sheet.width, rect.height / sheet.height));
            _bake.SetVector("_Profile", profile);
            _bake.SetVector("_Pupils", pupils);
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
            _forms.Dispose();
            UnityEngine.Object.Destroy(_bake);
        }
    }
}
