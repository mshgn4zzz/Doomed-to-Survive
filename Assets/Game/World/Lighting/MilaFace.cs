using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaFace
    {
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly SpriteRenderer _paint;
        private readonly Texture2D _details;
        private readonly Texture2D _cup;
        private readonly Vector4 _lips;
        private readonly Vector4 _lids;
        private Vector4 _shape;
        private Sprite _drawing;
        private Sprite _cupPose;
        private bool _isApplied;

        public MilaFace(ArtLibrary art, SpriteRenderer paint)
        {
            _paint = paint;
            Sprite speech = art.Get("Speak");
            _details = speech.texture;
            _cup = art.Get("Item16").texture;
            _lips = GetDetails(speech, 87.6f, 112.6f);
            _lids = GetDetails(art.Get("Blink"), 85.7f, 94.2f);
        }

        public bool IsSpeaking { get; private set; }

        public void Clear()
        {
            if (_isApplied == false)
            {
                return;
            }

            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaFace", Vector4.zero);
            _paint.SetPropertyBlock(_properties);
            _isApplied = false;
            IsSpeaking = false;
        }

        public void SetCup(bool isHolding)
        {
            Sprite pose = null;

            if (isHolding)
            {
                pose = _paint.sprite;
            }

            if (pose == _cupPose)
            {
                return;
            }

            _cupPose = pose;
            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaCup", GetLabel(pose));

            if (pose != null)
            {
                _properties.SetTexture("_MilaDetails", _cup);
            }

            _paint.SetPropertyBlock(_properties);
        }

        public void Pose(Mood mood, float mouth, bool isBlinking)
        {
            Vector4 shape = GetShape(mood);
            shape.z = mouth;

            if (isBlinking)
            {
                shape.w = 1;
            }

            if (_isApplied && _shape == shape && _drawing == _paint.sprite)
            {
                return;
            }

            Vector4 region = GetFace(_paint.sprite);

            if (region.z <= 0)
            {
                Clear();
                return;
            }

            _shape = shape;
            _drawing = _paint.sprite;
            IsSpeaking = mouth > 0;
            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaFace", region);
            _properties.SetVector("_MilaMood", shape);
            _properties.SetVector("_MilaLips", _lips);
            _properties.SetVector("_MilaLids", _lids);
            _properties.SetTexture("_MilaDetails", _details);
            _paint.SetPropertyBlock(_properties);
            _isApplied = true;
        }

        private Vector4 GetLabel(Sprite pose)
        {
            if (pose == null)
            {
                return Vector4.zero;
            }

            switch (pose.name)
            {
                case "StewOpen":
                    return Locate(pose, 81, 217, 21.7f, 16);

                case "StewScoop":
                    return Locate(pose, 84, 220, 21.7f, 16);

                case "StewEat":
                    return Locate(pose, 76.5f, 217, 21.4f, 16);

                case "MilkOpen":
                    return Locate(pose, 83, 233, 18.6f, -15.5f);

                case "MilkRaise":
                    return Locate(pose, 55, 155, 18.6f, -15.5f);

                case "MilkTaste":
                    return Locate(pose, 55, 110, 19.7f, -14.6f);

                default:
                    return Vector4.zero;
            }
        }

        private Vector4 Locate(Sprite pose, float x, float y, float width, float height)
        {
            Rect r = pose.rect;
            return new Vector4(x / r.width, 1 - y / r.height, width / r.width, height / r.height);
        }

        private Vector4 GetDetails(Sprite drawing, float x, float y)
        {
            float width = drawing.texture.width;
            float height = drawing.texture.height;
            return new Vector4((drawing.rect.xMin + x) / width, (drawing.rect.yMax - y) / height, 1 / width,
                -1 / height);
        }

        private Vector4 GetFace(Sprite drawing)
        {
            float width = drawing.rect.width;
            float height = drawing.rect.height;

            switch (drawing.name)
            {
                case "Idle":
                    return new Vector4(149.5f, 182.3f, width, height);

                case "Smile":
                    return new Vector4(152.6f, 181, width, height);

                case "Hi":
                    return new Vector4(156.4f, 181.6f, width, height);

                default:
                    return Vector4.zero;
            }
        }

        private Vector4 GetShape(Mood mood)
        {
            switch (mood)
            {
                case Mood.Relieved:
                case Mood.Grateful:
                    return new Vector4(.54f, .29f, 0, .04f);

                case Mood.Amused:
                    return new Vector4(.11f, 0, 0, .07f);

                case Mood.Worried:
                    return new Vector4(1, .95f, 0, -.09f);

                case Mood.Offended:
                    return new Vector4(-.91f, .89f, 0, .31f);

                case Mood.Exhausted:
                    return new Vector4(.7f, .78f, 0, .43f);

                default:
                    return new Vector4(.2f, .47f, 0, 0);
            }
        }
    }
}
