using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaFace
    {
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly SpriteRenderer _paint;
        private readonly MilaLandmarks _landmarks;
        private readonly Texture2D _details;
        private readonly Texture2D _cup;
        private readonly Vector4 _lips;
        private readonly Vector4 _lids;
        private Texture2D _gestures;
        private Vector4 _shape;
        private Vector4 _region;
        private Vector4 _plane;
        private Vector4 _ears;
        private Vector2 _glance;
        private Sprite _drawing;
        private Sprite _cupPose;
        private bool _isApplied;

        public MilaFace(ArtLibrary art, SpriteRenderer paint)
        {
            _paint = paint;
            _landmarks = art.Landmarks;
            Sprite speech = art.Get("Speak");
            _details = speech.texture;
            _cup = art.Get("Item16").texture;
            _lips = GetDetails(speech, 87.6f, 112.6f);
            _lids = GetDetails(art.Get("Blink"), 85.7f, 94.2f);
        }

        public bool IsSpeaking { get; private set; }
        public bool IsApplied => _isApplied;

        public void Clear()
        {
            if (_isApplied == false)
            {
                return;
            }

            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaFace", Vector4.zero);
            _properties.SetVector("_MilaReaction", Vector4.zero);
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
                _properties.SetTexture("_MilaEnamel", _cup);
            }

            _paint.SetPropertyBlock(_properties);
        }

        public void Pose(Mood mood, float mouth, bool isBlinking, float seconds, bool isListening)
        {
            Vector4 shape = GetShape(mood);
            Vector2 glance = GetGlance(mood, seconds, isListening);
            shape.z = mouth;

            if (isBlinking)
            {
                shape.w = 1;
            }

            Vector4 ears = GetEars(mood, seconds, isListening);
            if (_isApplied && _shape == shape && _drawing == _paint.sprite && _glance == glance && _ears == ears)
            {
                return;
            }

            if (_drawing != _paint.sprite)
            {
                _drawing = _paint.sprite;
                string name = _drawing.name;
                _region = GetFace(_drawing, name);
                _plane = GetSpeechPlane(name);
            }

            if (_region.z <= 0)
            {
                Clear();
                return;
            }

            _shape = shape;
            _glance = glance;
            _ears = ears;
            IsSpeaking = mouth > 0;
            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaFace", _region);
            _properties.SetVector("_MilaMood", shape);
            _properties.SetVector("_MilaGlance", glance);
            _properties.SetVector("_MilaSpeechPlane", _plane);
            _properties.SetVector("_MilaEars", ears);
            _properties.SetVector("_MilaLips", _lips);
            _properties.SetVector("_MilaLids", _lids);
            _properties.SetTexture("_MilaDetails", _details);
            _paint.SetPropertyBlock(_properties);
            _isApplied = true;
        }

        public void SetReaction(InkGesture act)
        {
            if (_gestures == null)
            {
                _gestures = Resources.Load<Texture2D>("Paper/MilaGestures");
            }

            _paint.GetPropertyBlock(_properties);
            _properties.SetTexture("_MilaGestures", _gestures);
            _properties.SetVector("_MilaReaction", act.Reaction);
            _properties.SetVector("_MilaGlance", act.Gaze);
            _properties.SetVector("_MilaEars", _ears + act.Ears);
            _paint.SetPropertyBlock(_properties);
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

        private Vector4 GetFace(Sprite drawing, string name)
        {
            float width = drawing.rect.width;
            float height = drawing.rect.height;

            switch (name)
            {
                case "Idle":
                    return new Vector4(149.5f, 182.3f, width, height);

                case "Smile":
                    return new Vector4(152.6f, 181, width, height);

                case "Hi":
                    return new Vector4(156.4f, 181.6f, width, height);

                case "Turn30":
                    return new Vector4(128.7f, 148, width, height);

                case "Turn60":
                    return new Vector4(135.4f, 146, width, height);

                case "Side":
                    return new Vector4(174, 182, width, height);

                case "LowFront":
                    return new Vector4(169.2f, 236.7f, width, height);

                case "Care":
                    return new Vector4(184.1f, 201.7f, width, height);

                case "Wonder":
                    return new Vector4(148.8f, 132, width, height);

                case "Startle":
                    return new Vector4(148.4f, 126.2f, width, height);

                case "Alarm":
                    return new Vector4(95.5f, 119.6f, width, height);

                case "Down":
                    return new Vector4(244.4f, 213.8f, width, height);

                default:
                    Vector4 focus = _landmarks.GetFocus(name);
                    if (focus.z > 0)
                    {
                        return new Vector4(focus.x, focus.y, width, height);
                    }

                    return Vector4.zero;
            }
        }

        private Vector4 GetSpeechPlane(string name)
        {
            switch (name)
            {
                case "Turn30":
                    return new Vector4(1, -.014f, -1, .836f);

                case "Turn60":
                    return new Vector4(.977f, .211f, -2, .826f);

                case "Side":
                    return new Vector4(.954f, .296f, -3, 1);

                case "Push":
                    return new Vector4(.971f, .239f, 7.34f, .221f);

                case "PrepareAid":
                    return new Vector4(.999f, -.036f, 3.48f, .48f);

                case "OfferAid":
                    return new Vector4(.998f, -.071f, 5.47f, .51f);

                case "LowFront":
                    return new Vector4(1, .025f, 5.8f, .76f);

                case "Care":
                    return new Vector4(.981f, -.193f, 6.2f, .685f);

                case "Wonder":
                    return new Vector4(.973f, -.23f, 5.38f, .29f);

                case "Startle":
                    return new Vector4(.999f, -.046f, 4.65f, .46f);

                case "Alarm":
                    return new Vector4(.983f, .184f, 4.46f, .59f);

                case "Down":
                    return new Vector4(.98f, -.199f, 7.24f, .71f);

                case "Idle":
                case "Smile":
                case "Hi":
                    return Vector4.zero;

                default:
                    Vector4 focus = _landmarks.GetFocus(name);
                    if (focus.w > .5f)
                    {
                        return new Vector4(.949f, .313f, -3, focus.z / 12.5f);
                    }

                    return new Vector4(1, 0, -1, focus.z / 12.5f);
            }
        }

        private Vector4 GetEars(Mood mood, float seconds, bool isListening)
        {
            float time = Mathf.Floor(seconds * 17) / 17;
            float delay = Mathf.Max(time - .091f, 0);
            float quiver = Mathf.Sin(27 * delay) * Mathf.Exp(-7 * delay);
            float lift = 1.13f;
            float sweep = 0;

            switch (mood)
            {
                case Mood.Offended:
                    lift = -5.3f;
                    sweep = -2.72f;
                    break;

                case Mood.Worried:
                    lift = -4.23f;
                    sweep = 2.98f;
                    float response = Mathf.Max(0, time - .856f);
                    quiver += Mathf.Sin(23 * response) * Mathf.Exp(-6.07f * response);
                    break;

                case Mood.Exhausted:
                    lift = -8.3f;
                    break;

                case Mood.Grateful:
                case Mood.Relieved:
                    lift = 1.85f - 6.2f * Mathf.Exp(-3.9f * time);
                    break;

                case Mood.Amused:
                    lift = 5.18f;
                    sweep = -1.61f;
                    break;
            }

            if (isListening)
            {
                lift += 3.4f;
            }

            float left = lift + sweep + 6.4f * quiver;
            float right = lift - .4f * sweep + 2.34f * quiver;
            float bob = 3.79f * Mathf.Sin(time * 3.17f) - quiver * 5.33f;
            return new Vector4(left, right, bob, sweep * .51f + 2.8f * quiver);
        }

        private Vector2 GetGlance(Mood mood, float seconds, bool isListening)
        {
            if (isListening)
            {
                return new Vector2(.53f, -.62f);
            }

            float time = Mathf.Repeat(seconds, 5.37f);

            switch (mood)
            {
                case Mood.Offended:
                    if (time < 1.28f || time > 4.3f)
                    {
                        return new Vector2(-3.29f, -.57f);
                    }

                    break;

                case Mood.Worried:
                    if (time > .88f && time < 1.52f)
                    {
                        return new Vector2(3.14f, -.79f);
                    }

                    if (time >= 1.52f && time < 1.89f)
                    {
                        return new Vector2(2.46f, .31f);
                    }

                    break;

                case Mood.Grateful:
                case Mood.Relieved:
                    if (time < .38f || time > 2.58f && time < 3.19f)
                    {
                        return new Vector2(-1.72f, 1.42f);
                    }

                    break;

                case Mood.Exhausted:
                    if (time > 1.09f && time < 3.55f)
                    {
                        return new Vector2(1.13f, 1.61f);
                    }

                    break;
            }

            if (time > 2.23f && time < 2.61f)
            {
                return new Vector2(-.83f, .45f);
            }

            return Vector2.zero;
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
