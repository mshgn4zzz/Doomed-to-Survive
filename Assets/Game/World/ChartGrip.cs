using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class ChartGrip : IDisposable
    {
        public const float Width = 2080;
        public const float Height = Width * 9 / 16;
        public const float Drop = 417;
        private const float Depth = .681f;
        private readonly Camera _camera;
        private readonly Transform _holder;
        private readonly Transform _left;
        private readonly Transform _right;
        private readonly Transform _leftArm;
        private readonly Transform _rightArm;
        private readonly Transform _leftThumb;
        private readonly Transform _rightThumb;
        private readonly Material _depth;
        private readonly float _scale;
        private readonly int _normalMask;

        public ChartGrip(PaperHands hands, PropLibrary art)
        {
            Shader mask = Resources.Load<Shader>("FoldDepth");

            if (mask == null)
            {
                throw new MissingReferenceException("The folded sheet requires a depth shader.");
            }

            _camera = hands.Camera;
            _normalMask = _camera.cullingMask;
            _scale = Depth * 2 * Mathf.Tan(_camera.fieldOfView * .5f * Mathf.Deg2Rad) / Height;
            _holder = new GameObject("Carried floor plan").transform;
            _holder.SetParent(_camera.transform, false);
            _holder.gameObject.layer = FieldRig.ChartLayer;
            _left = art.Add("PaperPalm", _holder, FieldRig.ChartLayer, true);
            _right = art.Add("PaperPalm", _holder, FieldRig.ChartLayer, true);
            _left.localScale = new Vector3(-1, 1, 1);
            _leftThumb = art.Add("PaperThumb", _left, FieldRig.ChartLayer, true);
            _rightThumb = art.Add("PaperThumb", _right, FieldRig.ChartLayer, true);
            _leftArm = art.Add("Sleeve", _holder, FieldRig.ChartLayer, true);
            _rightArm = art.Add("Sleeve", _holder, FieldRig.ChartLayer, true);

            var sheet = new GameObject("Paper depth", typeof(MeshFilter), typeof(MeshRenderer));
            sheet.layer = FieldRig.ChartLayer;
            sheet.transform.SetParent(_holder, false);
            sheet.transform.localPosition = new Vector3(0, Drop * _scale, Depth);
            sheet.transform.localScale = new Vector3(_scale, _scale, 1);
            _depth = new Material(mask);
            Surface = new Mesh { name = "Fold silhouette" };
            Surface.MarkDynamic();
            sheet.GetComponent<MeshFilter>().sharedMesh = Surface;
            MeshRenderer renderer = sheet.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _depth;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _holder.gameObject.SetActive(false);
        }

        public Mesh Surface { get; }
        public RenderTexture Frame => _camera.targetTexture;
        public Vector4 LeftContact { get; private set; }
        public Vector4 RightContact { get; private set; }

        public void Open(float left, float right, float fraction, float turn, float stride)
        {
            if (_holder.gameObject.activeSelf == false)
            {
                _holder.gameObject.SetActive(true);
                _camera.cullingMask = 1 << FieldRig.ChartLayer;
            }

            float tug = Mathf.Sin(fraction * Mathf.PI);
            float slip = Mathf.Clamp(turn * .05f, -2, 2);
            float leftFold = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.19f, .8f, fraction));
            float rightFold = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .93f, fraction));
            Place(_left, _leftThumb, _leftArm, -1, left, -169 - 26 * tug, leftFold, slip + stride);
            Place(_right, _rightThumb, _rightArm, 1, right, -137 + 11 * tug, rightFold, slip - stride);
            LeftContact = Project(_leftThumb);
            RightContact = Project(_rightThumb);
        }

        public void Close()
        {
            if (_camera != null)
            {
                _camera.cullingMask = _normalMask;
            }

            if (_holder != null)
            {
                _holder.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            Close();

            if (_holder != null)
            {
                UnityEngine.Object.Destroy(_holder.gameObject);
            }

            UnityEngine.Object.Destroy(Surface);
            UnityEngine.Object.Destroy(_depth);
        }

        private Vector4 Project(Transform thumb)
        {
            Vector3 tip = _camera.WorldToViewportPoint(thumb.TransformPoint(-.037f, .028f, -.013f));
            Vector3 pad = _camera.WorldToViewportPoint(thumb.TransformPoint(.022f, -.017f, -.033f));
            return new Vector4((tip.x - .5f) * Width, (tip.y - .5f) * Height - Drop,
                (pad.x - .5f) * Width, (pad.y - .5f) * Height - Drop);
        }

        private void Place(Transform palm, Transform thumb, Transform sleeve, float side, float across, float high,
            float spread, float sway)
        {
            float pull = 1 - spread;
            Vector3 at = new Vector3(side * (across - 7) * _scale, (Drop + high) * _scale, Depth);
            Quaternion spin = Quaternion.Euler(1, side * (2 + 2 * pull), side * (-7 - 14 * pull) + sway);
            palm.SetLocalPositionAndRotation(at, spin);
            thumb.localRotation = Quaternion.Euler(-6 * pull, -2 * pull, 6 * pull + sway);
            Vector3 wrist = at + spin * new Vector3(.067f * side, -.063f, -.024f);
            var elbow = new Vector3(side * (.512f - .146f * pull), -.396f, .489f);
            Vector3 axis = wrist - elbow;
            sleeve.SetLocalPositionAndRotation(elbow + axis * .939f, Quaternion.LookRotation(axis));
            sleeve.localScale = new Vector3(.9f, .9f, axis.magnitude * .939f / .48f);
        }
    }
}
