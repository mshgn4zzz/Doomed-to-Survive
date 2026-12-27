using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class MilaSculpture : IDisposable
    {
        private readonly AnimationClip _poses;
        private readonly Material _skin;
        private readonly Material _outline;
        private readonly GameObject _root;
        private int _sample = -1;

        public MilaSculpture(StudyAssets assets)
        {
            _poses = assets.Poses;
            _skin = new Material(assets.Skin);
            _outline = new Material(assets.Skin);
            _outline.SetFloat("_Contour", 1f);
            _root = UnityEngine.Object.Instantiate(assets.Model);
            _root.name = "Mila • 3D";
            Transform = _root.transform;

            if (_root.TryGetComponent(out Animator animator))
            {
                animator.enabled = false;
            }

            foreach (SkinnedMeshRenderer part in _root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                part.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                part.updateWhenOffscreen = true;

                if (part.name.StartsWith("Ink.", StringComparison.Ordinal))
                {
                    part.sharedMaterial = _outline;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    part.receiveShadows = false;
                }
                else
                {
                    part.sharedMaterial = _skin;
                    part.shadowCastingMode = ShadowCastingMode.On;
                    part.receiveShadows = true;
                }
            }
        }

        public Transform Transform { get; }

        public void Show(StudyPlayback playback)
        {
            bool isVisible = playback.Layout != StudyLayout.Sprite;

            if (_root.activeSelf != isVisible)
            {
                _root.SetActive(isVisible);
            }

            if (isVisible == false || _sample == playback.Sample)
            {
                return;
            }

            _sample = playback.Sample;
            _poses.SampleAnimation(_root, _sample / _poses.frameRate);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_root);
            UnityEngine.Object.Destroy(_skin);
            UnityEngine.Object.Destroy(_outline);
        }
    }
}
