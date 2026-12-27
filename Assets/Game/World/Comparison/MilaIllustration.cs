using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class MilaIllustration : IDisposable
    {
        private const float DefaultSpan = 2.10f;
        private const float CrouchSpan = 2.64f;
        private readonly StudyAssets _assets;
        private readonly DirectionalFrames _views = new DirectionalFrames();
        private readonly Material _material;
        private readonly MeshFilter _filter;
        private readonly Mesh _sheet;
        private readonly Mesh _crouchSheet;
        private readonly GameObject _root;
        private int _lastFrame = -1;
        private int _lastView = -1;

        public MilaIllustration(StudyAssets assets)
        {
            _assets = assets;
            _root = new GameObject("Mila • 2D", typeof(MeshFilter), typeof(MeshRenderer));
            Transform = _root.transform;
            _filter = _root.GetComponent<MeshFilter>();
            _sheet = new ReliefSheet(false).Create();
            _crouchSheet = new ReliefSheet(true).Create();
            _material = new Material(assets.Illustration);
            MeshRenderer renderer = _root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        public Transform Transform { get; }
        public int ViewIndex => _views.Index;

        public void Reset()
        {
            _views.Reset();
        }

        public void Show(StudyPlayback playback, Vector3 observer)
        {
            bool isVisible = playback.Layout != StudyLayout.Model;

            if (_root.activeSelf != isVisible)
            {
                _root.SetActive(isVisible);
            }

            int view = _views.Select(Transform.InverseTransformPoint(observer));

            if (isVisible == false)
            {
                return;
            }

            if (_lastView != view)
            {
                _lastView = view;
                _material.SetFloat("_Frame", view);
            }

            if (_lastFrame == playback.Sample)
            {
                return;
            }

            float span = DefaultSpan;
            Mesh sheet = _sheet;
            Vector4 arms = Vector4.zero;

            if (playback.Motion == StudyMotion.Crouch)
            {
                span = CrouchSpan;
                sheet = _crouchSheet;
                arms = _assets.CrouchArmCentres;
            }

            if (_filter.sharedMesh != sheet)
            {
                _filter.sharedMesh = sheet;
            }

            _lastFrame = playback.Sample;
            _material.SetFloat("_Span", span);
            _material.SetVector("_ArmCentres", arms);
            _material.SetVector("_LegCentres", _assets.GetLegCentres(_lastFrame));
            _material.SetTexture("_Paint", _assets.GetInk(_lastFrame));
            _material.SetTexture("_Surface", _assets.GetSurface(_lastFrame));
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_root);
            UnityEngine.Object.Destroy(_sheet);
            UnityEngine.Object.Destroy(_crouchSheet);
            UnityEngine.Object.Destroy(_material);
        }
    }
}
