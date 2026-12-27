using System;
using UnityEngine;

namespace Landing.World
{
    [Serializable]
    public class StudyAssets
    {
        [SerializeField] private GameObject _model;
        [SerializeField] private AnimationClip _poses;
        [SerializeField] private Shader _illustration;
        [SerializeField] private Shader _skin;
        [SerializeField] private Texture2D[] _inks;
        [SerializeField] private Texture2D[] _surfaces;
        [SerializeField] private Vector4 _crouchArmCentres;
        [SerializeField] private Vector4[] _legCentres;

        public GameObject Model => _model;
        public AnimationClip Poses => _poses;
        public Shader Illustration => _illustration;
        public Shader Skin => _skin;
        public Vector4 CrouchArmCentres => _crouchArmCentres;

        public Texture2D GetInk(int sample)
        {
            return _inks[sample];
        }

        public Texture2D GetSurface(int sample)
        {
            return _surfaces[sample];
        }

        public Vector4 GetLegCentres(int sample)
        {
            return _legCentres[sample];
        }

        public void Validate()
        {
            if (_model == null || _poses == null || _illustration == null || _skin == null)
            {
                throw new MissingReferenceException("The Mila comparison needs a model, pose samples and two shaders.");
            }

            int samples = Mathf.RoundToInt(_poses.length * _poses.frameRate) + 1;

            if (_poses.frameRate <= 0 || samples != StudyPlayback.SampleCount)
            {
                throw new InvalidOperationException("The Mila comparison clip is missing poses.");
            }

            if (_inks == null || _surfaces == null || _legCentres == null || _inks.Length != samples ||
                _surfaces.Length != samples || _legCentres.Length != samples)
            {
                throw new InvalidOperationException("Every pose needs two atlases and the lower layer offsets.");
            }

            if (_crouchArmCentres.x >= 0 || _crouchArmCentres.z <= 0)
            {
                throw new InvalidOperationException("The crouching frame needs the left and right arm offsets.");
            }

            for (int i = 0; i < _inks.Length; i++)
            {
                Texture2D ink = _inks[i];
                Texture2D surface = _surfaces[i];

                if (ink == null || surface == null)
                {
                    throw new MissingReferenceException($"Missing directional atlas for pose {i}.");
                }

                bool isFullSize = ink.height == ink.width * 2;
                bool isPortraitSheet = ink.height == ink.width * 3;

                if (ink.width != surface.width || ink.height != surface.height ||
                    (isFullSize == false && isPortraitSheet == false) ||
                    ink.isDataSRGB == false || surface.isDataSRGB)
                {
                    throw new InvalidOperationException($"Invalid atlas size or colour space at pose {i}.");
                }
            }
        }
    }
}
