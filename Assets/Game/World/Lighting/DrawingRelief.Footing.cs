using UnityEngine;

namespace Landing.World
{
    public partial class DrawingRelief
    {
        private void BindFooting(string[] row, Vector3 heading, Vector4 stride, bool isEnabled)
        {
            if (_isMila == false)
            {
                return;
            }

            Vector4 feet = Vector4.zero;
            if (isEnabled && stride.y == 0 && heading.sqrMagnitude > .5f)
            {
                feet = GetFooting(row);
            }

            _properties.SetVector("_Footing", feet);
            _mark.SetVector("_Footing", feet);
            Shadow.SetFooting(feet.x);
            if (feet.x > 0)
            {
                bool isLow = row == Views.Crouch;
                _properties.SetVector("_LegFit", GetLegFit(isLow));
                if (Mathf.Abs(feet.y) < .6f)
                {
                    BindProfile(isLow);
                }
                else
                {
                    string source = _frameName;
                    if (_steps != null)
                    {
                        source = _steps.name;
                    }

                    _properties.SetVector("_Ankles", GetAnkles(source));
                }
            }
        }

        private Vector4 GetLegFit(bool isLow)
        {
            const float Rows = 96;
            if (isLow)
            {
                float ankle = .036f;
                if (_frameName == "LowNear")
                {
                    ankle = .069f;
                }
                else if (_frameName == "LowFar")
                {
                    ankle = -.024f;
                }

                return new Vector4(20 / Rows, 1, ankle, .22f);
            }

            if (NeedsNearAnkles())
            {
                return new Vector4(42 / Rows, .785f, .024f, .37f);
            }

            return new Vector4(36 / Rows, 1, .024f, .37f);
        }

        private void BindProfile(bool isLow)
        {
            Sprite body = _paint.sprite;
            Sprite profile = body;
            if (isLow == false)
            {
                profile = _art.Get("Side");
            }

            Rect area = profile.rect;
            Texture2D texture = profile.texture;
            Vector4 pupils = _art.Landmarks.GetPupils(profile.name);
            RenderTexture surface = _sheet.GetSurface(profile, GetProfile(profile), pupils);
            var rect = new Vector4(area.x / texture.width, area.y / texture.height,
                area.width / texture.width, area.height / texture.height);
            var fit = new Vector4(body.pivot.x / body.rect.height, body.rect.width / body.rect.height,
                profile.pivot.x / area.height, area.height / area.width);
            _properties.SetTexture("_Steps", texture);
            _properties.SetTexture("_StepSurface", surface);
            _properties.SetVector("_StepRect", rect);
            _properties.SetVector("_Ankles", fit);
        }

        private Vector4 GetFooting(string[] row)
        {
            float span;
            if (row == Views.Standing || Views.Index == 0 && (_frameName == "Smile" || _frameName == "Hi"))
            {
                span = MilaFootwork.StandingSpan;
            }
            else if (row == Views.Crouch)
            {
                span = MilaFootwork.KneelingSpan;
            }
            else if (row == Views.Pistol || row == Views.Rifle || Views.IsGunLifted(row))
            {
                span = MilaFootwork.GuardSpan;
            }
            else
            {
                return Vector4.zero;
            }

            float axis = 1;
            if (Views.Angle > 90 && Views.Angle < 270)
            {
                axis = -1;
            }

            float mirror = 1;
            if (_paint.flipX)
            {
                mirror = -1;
            }

            if (row == Views.Standing)
            {
                if (Views.Column == 1 || Views.Column == 5)
                {
                    axis *= .75f;
                }
                else if (Views.Column == 2 || Views.Column == 4)
                {
                    axis *= .5f;
                }
            }

            if (row == Views.Crouch && (Views.Column == 1 || Views.Column == 3))
            {
                axis *= .5f;
            }

            if (Views.Angle == 90 || Views.Angle == 270)
            {
                axis = 0;
            }

            return new Vector4(span, axis, mirror, MilaFootwork.RestDepth);
        }

        private Vector4 GetAnkles(string name)
        {
            switch (name)
            {
                case "Idle":
                    return new Vector4(-.052f, .048f, .003f, .003f);

                case "Hi":
                case "Smile":
                    return new Vector4(-.053f, .053f, .003f, .003f);

                case "Turn30":
                    return new Vector4(-.068f, .034f, .004f, .013f);

                case "Turn150":
                    return new Vector4(-.069f, .023f, .013f, .004f);

                case "Back":
                    return new Vector4(-.042f, .056f, .003f, .003f);

                case "LowFront":
                    return new Vector4(-.079f, .073f, .005f, .005f);

                case "LowBack":
                    return new Vector4(-.082f, .08f, .005f, .005f);

                case "Reload":
                    return new Vector4(-.131f, .083f, .007f, .019f);

                case "ReloadRifle":
                    return new Vector4(-.097f, .083f, .007f, .009f);

                case "ReloadFront":
                case "ReloadRifleFront":
                case "AimFront":
                case "AimRifleFront":
                    return new Vector4(-.137f, .135f, .005f, .005f);

                case "ReloadBack":
                case "ReloadRifleBack":
                case "AimBack":
                case "AimRifleBack":
                    return new Vector4(-.137f, .126f, .007f, .007f);

                case "ReloadFar":
                case "ReloadRifleFar":
                case "AimFar":
                case "AimRifleFar":
                    return new Vector4(-.125f, .099f, .02f, .006f);

                case "Ready":
                    return new Vector4(-.143f, .147f, .005f, .005f);

                case "WatchRifle":
                    return new Vector4(-.138f, .039f, .005f, .012f);

                case "PistolNear":
                case "RifleNear":
                    return new Vector4(-.115f, .086f, .009f, .013f);

                case "PistolFar":
                case "RifleFar":
                    return new Vector4(-.093f, .035f, .014f, .008f);

                case "PistolBack":
                case "RifleBack":
                    return new Vector4(-.086f, .076f, .007f, .007f);

                default:
                    throw new System.ArgumentException(name);
            }
        }
    }
}
