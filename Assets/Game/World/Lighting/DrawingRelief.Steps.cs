using UnityEngine;

namespace Landing.World
{
    public partial class DrawingRelief
    {
        private Sprite _stepPose;
        private Sprite _steps;
        private RenderTexture _stepSurface;
        private bool _isStepMirrored;
        private bool _isPoseMirrored;

        private void BindSteps(Vector4 stride, Vector4 stance, bool isEnabled)
        {
            bool isAiming = isEnabled && IsRaisedWeapon() && stride.y == 0 &&
                (Views.Column == 1 || Views.Column == 3);
            if (_isMila == false || stride.y < .5f && isAiming == false || stance.w <= 0)
            {
                if (_steps != null)
                {
                    _properties.SetVector("_StepCut", Vector4.zero);
                    _mark.SetVector("_FootSpan", Vector4.zero);
                    _steps = null;
                }

                return;
            }

            int phase = Mathf.FloorToInt(stride.x);
            int bearing = (int)stride.z;
            bool isMirror = phase == 3 && (bearing == 0 || bearing == 4);
            string key = Views.Walking[phase][bearing];
            if (isAiming)
            {
                key = Views.Pistol[Views.Column];
            }
            else if (isMirror)
            {
                key = Views.Walking[1][bearing];
            }

            Sprite step = _art.Get(key);
            Sprite pose = _paint.sprite;
            if (pose == _stepPose && step == _steps && isMirror == _isStepMirrored &&
                _paint.flipX == _isPoseMirrored && _stepSurface.IsCreated())
            {
                return;
            }

            _stepPose = pose;
            _steps = step;
            _isStepMirrored = isMirror;
            _isPoseMirrored = _paint.flipX;
            _stepSurface = _sheet.GetSurface(step, GetProfile(step), _art.Landmarks.GetPupils(step.name));
            _properties.SetTexture("_StepSurface", _stepSurface);
            _properties.SetTexture("_Steps", step.texture);
            _mark.SetTexture("_Steps", step.texture);
            BindFeet(GetWaist(pose.name), GetStepBand(step.name));
        }

        private bool IsRaisedWeapon()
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
            if (_isStepMirrored)
            {
                centre = 1 - centre;
                axis = -1;
            }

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

                case "Front1":
                    return new Vector4(.467f, 22, 137, 0);

                case "Front2":
                    return new Vector4(.478f, 37, 155, .185f);

                case "Front3":
                    return new Vector4(.467f, 37, 153, 0);

                case "Away1":
                    return new Vector4(.455f, 35, 151, 0);

                case "Away2":
                    return new Vector4(.459f, 19, 137, 0);

                case "Away3":
                    return new Vector4(.453f, 20, 136, 0);

                case "Near1":
                    return new Vector4(.454f, 67, 163, .23f);

                case "Near3":
                    return new Vector4(.458f, 178, 359, .237f);

                case "Walk1":
                    return new Vector4(.434f, 120, 252, .299f);

                case "Walk3":
                    return new Vector4(.427f, 130, 266, .293f);

                case "Far1":
                    return new Vector4(.444f, 87, 179, .261f);

                case "Far2":
                    return new Vector4(.428f, 35, 131, -.817f);

                case "Near2":
                    return new Vector4(.379f, 53, 132, 0);

                case "Walk2":
                    return new Vector4(.361f, 86, 191, 0);

                case "Near4":
                    return new Vector4(.374f, 35, 162, 0);

                case "Walk4":
                    return new Vector4(.368f, 46, 212, 0);

                case "Far4":
                    return new Vector4(.374f, 28, 155, 0);

                case "Far3":
                    return new Vector4(.449f, 197, 368, .236f);

                default:
                    throw new System.ArgumentException(pose);
            }
        }
    }
}
