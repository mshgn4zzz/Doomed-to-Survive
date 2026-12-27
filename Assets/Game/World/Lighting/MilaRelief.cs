using System;
using UnityEngine;

namespace Landing.World
{
    public class MilaRelief
    {
        private readonly ArtLibrary _art;
        private readonly SpriteRenderer _paint;
        private readonly SpriteRenderer _contact;
        private readonly MaterialPropertyBlock _mark;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private Sprite _lastSprite;
        private RenderTexture _surface;
        private Vector3 _lastForward;
        private string[] _lastRow;
        private int _lastView = -1;
        private bool _isEnabled;

        public MilaRelief(ArtLibrary art, SpriteRenderer paint, SpriteRenderer contact, MaterialPropertyBlock mark)
        {
            _art = art;
            _paint = paint;
            _contact = contact;
            _mark = mark;
        }

        public DirectionalFrames Views { get; } = new DirectionalFrames();

        public void Apply(string[] row, Vector3 forward, bool isEnabled)
        {
            Sprite sprite = _paint.sprite;

            if (sprite == _lastSprite && _lastForward == forward && _lastRow == row && isEnabled == _isEnabled &&
                _lastView == Views.Index && (isEnabled == false || _surface.IsCreated()))
            {
                return;
            }

            _paint.GetPropertyBlock(_properties);
            Vector4 profile = Vector4.zero;

            if (isEnabled)
            {
                profile = GetProfile(sprite);
                _surface = _art.Relief.Surface(sprite, profile);
                _properties.SetTexture("_Relief", _surface);
            }

            _properties.SetVector("_MilaBody", profile);
            var aspect = new Vector4(sprite.rect.width / sprite.rect.height, 0, 0, 0);

            if (isEnabled && row != null)
            {
                Vector3 view = Quaternion.AngleAxis(Views.Angle, Vector3.up) * forward;
                _properties.SetVector("_MilaTurn", new Vector4(view.x, view.z, forward.x, forward.z));
                BindGrid(_art.Guides.GetRect(sprite.name), view);
                aspect.y = GetAspect(row[0]);
                aspect.z = GetAspect(row[row.Length / 2]);
                aspect.w = GetAspect(row[row.Length - 1]);

                if (row != _lastRow || _isEnabled == false)
                {
                    float front = BindShadow(row[0], "_MilaFront", "_View45");
                    float side = BindShadow(row[row.Length / 2], "_MilaSide", "_View90");
                    float back = BindShadow(row[row.Length - 1], "_MilaBack", "_View180");
                    _properties.SetVector("_MilaPivots", new Vector4(front, side, back, Views.SectorsPerRadian));
                }
            }
            else
            {
                _properties.SetVector("_MilaTurn", Vector4.zero);
                BindGrid(Vector4.zero, Vector3.zero);
            }

            _properties.SetVector("_MilaAspects", aspect);
            _paint.SetPropertyBlock(_properties);
            _lastSprite = sprite;
            _lastView = Views.Index;
            _lastForward = forward;
            _lastRow = row;
            _isEnabled = isEnabled;
        }

        private void BindGrid(Vector4 rect, Vector3 view)
        {
            if (Views.IsMirrored)
            {
                rect.w = -rect.w;
            }

            _properties.SetVector("_MilaGrid", rect);
            _mark.SetVector("_MilaGrid", rect);

            if (rect.z > 0)
            {
                _properties.SetTexture("_MilaBend", _art.Guides.Grid);
                _mark.SetTexture("_MilaBend", _art.Guides.Grid);
                _mark.SetVector("_FootView", new Vector4(view.x, view.z, Views.SectorsPerRadian, 0));
            }

            _contact.SetPropertyBlock(_mark);
        }

        private float GetAspect(string name)
        {
            Rect rect = _art.Get(name).rect;
            return rect.width / rect.height;
        }

        private float BindShadow(string name, string rectProperty, string textureProperty)
        {
            Sprite frame = _art.Get(name);
            Rect r = frame.rect;
            Texture2D texture = frame.texture;
            _properties.SetTexture(textureProperty, texture);
            _properties.SetVector(rectProperty, new Vector4(r.x / texture.width, r.y / texture.height,
                r.width / texture.width, r.height / texture.height));
            return frame.pivot.x / r.width;
        }

        private Vector4 GetProfile(Sprite frame)
        {
            float axis = frame.pivot.x / frame.rect.width;

            switch (frame.name)
            {
                case "Idle":
                case "Blink":
                    return new Vector4(.53f, .53f, .052f, 1);

                case "Smile":
                    return new Vector4(.50f, .50f, .052f, 1);

                case "Turn30":
                    return new Vector4(.48f, .55f, .046f, 1);

                case "Turn60":
                    return new Vector4(.48f, .56f, .031f, 1);

                case "Side":
                    return new Vector4(.52f, .61f, 0, 1);

                case "Turn120":
                    return new Vector4(.51f, .51f, .033f, 1);

                case "Turn150":
                    return new Vector4(.48f, .48f, .045f, 1);

                case "Back":
                    return new Vector4(.5f, .5f, .052f, 1);

                case "LowFront":
                    return new Vector4(.51f, .51f, .078f, 2);

                case "LowNear":
                    return new Vector4(.62f, .55f, .069f, 2);

                case "LowSide":
                    return new Vector4(.60f, .49f, 0, 2);

                case "LowFar":
                    return new Vector4(.57f, .51f, .045f, 2);

                case "LowBack":
                    return new Vector4(.5f, .5f, .082f, 2);
            }

            if (Array.IndexOf(Views.Pistol, frame.name) >= 0 || Array.IndexOf(Views.Rifle, frame.name) >= 0)
            {
                float stance = .07f;

                if (frame.name == "PistolSide" || frame.name == "RifleSide")
                {
                    stance = .019f;
                }

                return new Vector4(axis, axis, stance, 4);
            }

            if (frame.texture.name == "Step" || frame.texture.name == "Stride" ||
                frame.texture.name == "MilaStride" || frame.texture.name == "MilaPass")
            {
                float stride = frame.rect.width / frame.rect.height;
                return new Vector4(axis, axis, Mathf.Clamp((stride - .27f) * .54f, .029f, .19f), 3);
            }

            float kind = 1;

            if (frame.rect.width / frame.rect.height > .5f)
            {
                kind = 5;
            }

            return new Vector4(axis, axis, .048f, kind);
        }
    }
}
