using UnityEngine;

namespace Landing.World
{
    public partial class DrawingRelief
    {
        private readonly MilaFootwork _walk = new MilaFootwork();
        private Sprite _stepPose;
        private Sprite _steps;
        private RenderTexture _stepSurface;
        private bool _isWalking;
        private bool _isPoseMirrored;

        private void BindSteps(Vector4 stride, Vector4 stance, bool isEnabled)
        {
            if (_isMila == false)
            {
                return;
            }

            bool isWalking = stride.y > 0;
            if (isWalking)
            {
                _walk.Apply(_properties);
                _walk.Apply(_mark);
            }

            bool isAiming = isEnabled && NeedsNearAnkles() && stance.w > 0 && Views.Column == 1;
            if ((isWalking == false || stance.w <= 0) && isAiming == false)
            {
                if (_steps != null)
                {
                    _properties.SetVector("_StepCut", Vector4.zero);
                    _mark.SetVector("_FootSpan", Vector4.zero);
                    _steps = null;
                }

                return;
            }

            Sprite step = _art.Get(Views.Pistol[Views.Column]);
            if (isWalking)
            {
                step = _art.Hems.GetLeg(Views.Column).Shoe;
            }

            Sprite pose = _paint.sprite;
            if (pose == _stepPose && step == _steps && _isWalking == isWalking &&
                _paint.flipX == _isPoseMirrored && _stepSurface.IsCreated())
            {
                return;
            }

            _stepPose = pose;
            _steps = step;
            _isWalking = isWalking;
            _isPoseMirrored = _paint.flipX;
            _stepSurface = _sheet.GetSurface(step, GetProfile(step), _art.Landmarks.GetPupils(step.name));
            _properties.SetTexture("_StepSurface", _stepSurface);
            _properties.SetTexture("_Steps", step.texture);
            _mark.SetTexture("_Steps", step.texture);
            if (isWalking)
            {
                BindWalk(pose, step);
                return;
            }

            BindFeet(GetWaist(pose.name), GetStepBand(step.name));
        }

        private bool NeedsNearAnkles()
        {
            return _frameName == "Aim" || _frameName == "AimRifle";
        }

        private void BindFeet(Vector4 belt, Vector4 band)
        {
            Rect torso = _stepPose.rect;
            Rect legs = _steps.rect;
            Texture2D texture = _steps.texture;
            float body = torso.width / torso.height;
            float width = legs.width * (belt.z - belt.y) / (torso.height * (band.z - band.y));
            float centre = (band.z + band.y) * .5f / legs.width;
            float seam = (belt.z + belt.y) * .5f / torso.height;
            float span = Mathf.Clamp(width, .92f * legs.width / legs.height, 1.08f * legs.width / legs.height);
            float axis = 1;
            var rect = new Vector4(legs.x / texture.width, legs.y / texture.height,
                legs.width / texture.width, legs.height / texture.height);
            var step = new Vector4(seam - centre * width, width - body, 1 / width, band.x / belt.x);
            var scale = new Vector4(seam - centre * span, span - body, axis, band.x / belt.x);
            if (_isPoseMirrored)
            {
                scale.w = -scale.w;
            }

            var cut = new Vector4(belt.x, belt.w / torso.width, band.w, .352f);
            var basis = new Vector4(legs.width / legs.height, _steps.pivot.x / legs.height, 0, 0);
            _properties.SetVector("_StepBasis", basis);
            _properties.SetVector("_StepFit", step);
            _properties.SetVector("_StepCut", cut);
            _properties.SetVector("_StepRect", rect);
            _properties.SetVector("_FootSpan", scale);
            _mark.SetVector("_StepRect", rect);
            _mark.SetVector("_FootSpan", scale);
        }

        private Vector4 GetWaist(string pose)
        {
            switch (pose)
            {
                case "Ready":
                    return new Vector4(.462f, 78, 295, 350);

                case "WatchRifle":
                    return new Vector4(.43f, 29, 139, 145);

                case "PistolNear":
                case "RifleNear":
                    return new Vector4(.431f, 26, 126, 129);

                case "PistolSide":
                case "RifleSide":
                    return new Vector4(.436f, 31, 105, 109);

                case "PistolFar":
                case "RifleFar":
                    return new Vector4(.433f, 23, 110, 113);

                case "PistolBack":
                case "RifleBack":
                    return new Vector4(.439f, 9, 111, 124);

                case "AimFront":
                case "AimRifleFront":
                    return new Vector4(.438f, 50, 230, 270);

                case "AimSide":
                case "AimRifleSide":
                    return new Vector4(.43f, 57, 162, 183);

                case "AimFar":
                case "AimRifleFar":
                    return new Vector4(.42f, 43, 211, 249);

                case "AimBack":
                case "AimRifleBack":
                    return new Vector4(.417f, 43, 225, 251);

                case "Aim":
                    return new Vector4(.461f, 62, 268, 416);

                case "AimRifle":
                    return new Vector4(.431f, 28, 137, 285);

                default:
                    throw new System.ArgumentException(pose);
            }
        }

        private Vector4 GetStepBand(string pose)
        {
            switch (pose)
            {
                case "PistolNear":
                    return new Vector4(.429f, 26, 126, 0);

                case "PistolFar":
                    return new Vector4(.431f, 23, 111, -.85f);

                default:
                    throw new System.ArgumentException(pose);
            }
        }
    }
}
