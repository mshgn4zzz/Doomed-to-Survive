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

            if (isEnabled && stride.y > .5f && stride.y < 2.5f && Mathf.FloorToInt(stride.x) % 2 == 0)
            {
                feet = GetStride(stride);
            }

            _properties.SetVector("_Footing", feet);
            _mark.SetVector("_Footing", feet);
            Shadow.SetFooting(feet.x);
            if (feet.x > 0)
            {
                bool isLow = row == Views.Crouch;
                _properties.SetVector("_LegFit", GetLegFit(isLow));
                if (feet.y == 0)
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

        private Vector4 GetStride(Vector4 stride)
        {
            Sprite source = _paint.sprite;
            if (_steps != null)
            {
                source = _steps;
            }

            float mirror = 1;
            if (_paint.flipX)
            {
                mirror = -1;
            }

            float reach = .173f;
            if (stride.y > 1.5f)
            {
                reach = .264f;
            }

            Rect area = source.rect;
            _properties.SetVector("_Ankles", GetStepAnchors(source.name));
            return new Vector4(-reach, area.width / area.height, mirror, source.pivot.x / area.height);
        }

        private Vector4 GetStepAnchors(string name)
        {
            switch (name)
            {
                case "Front1":
                    return new Vector4(.022f, .022f, .006f, .006f);

                case "Front3":
                    return new Vector4(-.025f, -.025f, .006f, .006f);

                case "Away1":
                    return new Vector4(.032f, .032f, .006f, .006f);

                case "Away3":
                    return new Vector4(.026f, .026f, .006f, .006f);

                case "Near1":
                    return new Vector4(-.191f, .14f, .058f, .006f);

                case "Near3":
                    return new Vector4(-.221f, .153f, .037f, .006f);

                case "Far1":
                    return new Vector4(-.201f, .162f, .006f, .034f);

                case "Far3":
                    return new Vector4(-.219f, .182f, .006f, .028f);

                case "Walk1":
                    return new Vector4(-.196f, .153f, .004f, .01f);

                case "Walk3":
                    return new Vector4(-.208f, .157f, .004f, .006f);

                case "Sprint1":
                    return new Vector4(-.358f, .301f, .009f, .06f);

                case "Sprint3":
                    return new Vector4(-.366f, .312f, .007f, .028f);

                default:
                    throw new System.ArgumentException(name);
            }
        }

        private Vector4 GetLegFit(bool isLow)
        {
            const float Rows = 96;
            if (isLow)
            {
                return new Vector4(20 / Rows, 1, .036f, .22f);
            }

            if (IsRaisedWeapon())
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
            const float AtRest = .051f;
            const float OnGuard = .108f;
            float span;
            if (row == Views.Standing || Views.Index == 0 && (_frameName == "Smile" || _frameName == "Hi"))
            {
                span = AtRest;
            }
            else if (row == Views.Crouch)
            {
                span = .077f;
            }
            else if (row == Views.Pistol || row == Views.Rifle || IsRaisedWeapon())
            {
                span = OnGuard;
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
                axis *= .75f;
            }

            if (Views.Angle == 90 || Views.Angle == 270)
            {
                axis = 0;
            }

            return new Vector4(span, axis, mirror, -.019f);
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

                case "Turn60":
                    return new Vector4(-.044f, .013f, .004f, .019f);

                case "Turn120":
                    return new Vector4(-.064f, .008f, .012f, .004f);

                case "Turn150":
                    return new Vector4(-.069f, .023f, .013f, .004f);

                case "Back":
                    return new Vector4(-.042f, .056f, .003f, .003f);

                case "LowFront":
                    return new Vector4(-.079f, .073f, .005f, .005f);

                case "LowNear":
                    return new Vector4(-.084f, .035f, .006f, .015f);

                case "LowFar":
                    return new Vector4(-.092f, .021f, .014f, .006f);

                case "LowBack":
                    return new Vector4(-.082f, .08f, .005f, .005f);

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
