using System;
using UnityEngine;
using UnityEngine.Sprites;

namespace Landing.World
{
    public class InkMount
    {
        private readonly ArtLibrary _art;
        private readonly InkPatterns _patterns;
        private readonly string _name;
        private Sprite _source;
        private Sprite _part;
        private bool _isPrecise;
        private Vector4 _rect;
        private Vector4 _profile;
        private Vector4 _pupils;
        private Vector4 _socket;

        public InkMount(ArtLibrary art, InkPatterns patterns, string name)
        {
            _art = art;
            _patterns = patterns;
            _name = name;
        }

        public Sprite Attach(MaterialPropertyBlock properties, string frame, bool isFlipped, bool isRelief,
            float crown = 0, Vector2 size = default, bool isPrecise = false)
        {
            Sprite source = _art.Get(frame);
            if (source != _source || _isPrecise != isPrecise)
            {
                _isPrecise = isPrecise;
                Bind(source);
            }

            Vector4 socket = _socket;
            if (isFlipped)
            {
                socket.z *= -1;
            }

            if (size.y > 0)
            {
                socket.z *= size.x / size.y;
                socket.w = size.y;
            }

            if (crown > 0)
            {
                socket.w = crown / (1 - socket.y);
            }

            properties.SetVector("_MilaSocket", socket);
            properties.SetVector("_SpriteRect", _rect);
            properties.SetVector("_MilaGrid", Vector4.zero);
            properties.SetVector("_MilaIntent", Vector4.zero);
            properties.SetVector("_MilaPupils", _pupils);
            properties.SetTexture("_MainTex", _source.texture);
            if (isRelief)
            {
                properties.SetTexture("_Relief", _art.Relief.GetSurface(_source, _profile, _pupils));
                properties.SetVector("_MilaBody", _profile);
            }

            return _part;
        }

        private void Bind(Sprite source)
        {
            foreach (InkPiece part in _patterns.GetPieces(source, _isPrecise))
            {
                if (part.Name != _name)
                {
                    continue;
                }

                _source = source;
                _part = part.Drawing;
                _rect = DataUtility.GetOuterUV(source);
                Rect area = source.rect;
                float aspect = area.width / area.height;
                float anchor = (source.pivot.x / area.height + part.Offset.x) / aspect;
                _socket = new Vector4(anchor, part.Offset.y, aspect, 1);
                _pupils = _art.Landmarks.GetPupils(source.name);
                _profile = new Vector4(area.width, area.height, area.height * .0093f, 1);
                return;
            }

            throw new InvalidOperationException("Missing " + _name + " for " + source.name);
        }
    }
}
