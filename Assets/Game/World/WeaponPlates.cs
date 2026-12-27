using System;
using Landing.Combat;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Landing.World
{
    public class WeaponPlates : IDisposable
    {
        private const float PageWidth = 6;
        private const float PageHeight = 5.4f;
        private readonly PropLibrary _props;
        private readonly Loadout _kit;
        private RenderTexture _sheet;

        public WeaponPlates(PropLibrary props, Loadout kit)
        {
            _props = props;
            _kit = kit;
        }

        public Texture GetSheet()
        {
            if (_sheet != null && _sheet.IsCreated())
            {
                return _sheet;
            }

            if (_sheet == null)
            {
                _sheet = new RenderTexture(1600, 1440, 24, RenderTextureFormat.ARGB32);
                _sheet.name = "Arsenal • plate";
                _sheet.antiAliasing = 4;
            }

            _sheet.Create();
            PrintSheet();
            return _sheet;
        }

        public void Dispose()
        {
            if (_sheet != null)
            {
                _sheet.Release();
                UnityEngine.Object.Destroy(_sheet);
            }
        }

        private void PrintSheet()
        {
            var lens = new GameObject("Arsenal • press").AddComponent<Camera>();
            lens.enabled = false;
            lens.transform.position = new Vector3(0, -184, 0);
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 9;
            lens.orthographic = true;
            lens.orthographicSize = PageHeight * .5f;
            lens.aspect = PageWidth / PageHeight;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.cullingMask = 1 << FieldRig.ModelLayer;
            lens.allowHDR = false;
            lens.allowMSAA = true;
            lens.targetTexture = _sheet;
            UniversalAdditionalCameraData data = lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;

            try
            {
                for (int i = 0; i < _kit.Size; i++)
                {
                    AddModel(lens.transform, i);
                }

                lens.Render();
            }
            finally
            {
                lens.targetTexture = null;
                lens.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(lens.gameObject);
            }
        }

        private void AddModel(Transform frame, int index)
        {
            WeaponId id = (WeaponId)index;
            Transform item = _props.Build(id, frame, FieldRig.ModelLayer, true);
            if (id == WeaponId.Pump)
            {
                item.Find("Pump.Shell").gameObject.SetActive(false);
            }

            float pitch = 11;
            Quaternion orientation = Quaternion.Euler(0, 78, 0);

            if (_kit.Get(id).IsMelee)
            {
                pitch = 21;
                orientation = Quaternion.Euler(0, 80, -6);
            }

            item.localRotation = Quaternion.Euler(8, 0, pitch) * orientation;
            MeshRenderer[] parts = item.GetComponentsInChildren<MeshRenderer>();
            Bounds bounds = parts[0].bounds;

            foreach (MeshRenderer piece in parts)
            {
                bounds.Encapsulate(piece.bounds);
            }

            float scale = Mathf.Min(2.69f / bounds.size.x, 1.49f / bounds.size.y);
            float x = -1.5f + index % 2 * 3;
            float y = 1.8f - index / 2 * 1.8f;
            Vector3 centre = (bounds.center - item.position) * scale;
            item.localScale = Vector3.one * scale;
            item.localPosition = new Vector3(x, y, 4) - centre;
        }
    }
}
