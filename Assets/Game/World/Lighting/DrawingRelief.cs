using UnityEngine;

namespace Landing.World
{
    public partial class DrawingRelief
    {
        private const float LensCorrection = .924f;
        private readonly ArtLibrary _art;
        private readonly bool _isMila;
        private readonly ReliefSheet _sheet;
        private readonly SpriteRenderer _paint;
        private readonly SpriteRenderer _contact;
        private readonly MaterialPropertyBlock _mark;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private Sprite _lastSprite;
        private string _frameName;
        private RenderTexture _surface;
        private Vector3 _lastForward;
        private Vector4 _lastStride;
        private Vector4 _lastStance;
        private string[] _lastRow;
        private int _lastView = -1;
        private bool _isEnabled;
        private bool _isFlipped;
        private Vector4 _pulse;
        private Vector4 _collar;

        public DrawingRelief(ArtLibrary art, SpriteRenderer paint, SpriteRenderer contact, MaterialPropertyBlock mark,
            bool isMila)
        {
            _art = art;
            _paint = paint;
            _contact = contact;
            _mark = mark;
            _isMila = isMila;
            _sheet = art.GetRelief(isMila);
            Shadow = new DrawingShadow(art.GetShadows(isMila), paint, Views);
        }

        public DirectionalFrames Views { get; } = new DirectionalFrames();
        public DrawingShadow Shadow { get; }
        public MilaFootwork Walk => _walk;

        public Vector2 FitPortrait(Vector2 point)
        {
            if (_collar.z == 0 || point.y <= _collar.w)
            {
                return point;
            }

            float blend = Mathf.InverseLerp(_collar.w, _collar.y, point.y);
            float scale = Mathf.SmoothStep(0, _collar.z, blend);
            return point + (point - new Vector2(_collar.x, _collar.y)) * scale;
        }

        public void Prepare(Sprite frame)
        {
            _sheet.Prepare(frame);
        }

        public void Flinch(Vector4 pulse)
        {
            if (_pulse == pulse)
            {
                return;
            }

            _pulse = pulse;
            Shadow.Flinch(pulse);
            _paint.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaPulse", pulse);
            _paint.SetPropertyBlock(_properties);
        }

        public void Apply(string[] row, Vector3 forward, bool isEnabled, Vector4 stride = default,
            Vector4 stance = default, MilaPace pace = default)
        {
            Sprite sprite = _paint.sprite;

            if (sprite != _lastSprite)
            {
                _frameName = sprite.name;
                if (_isMila)
                {
                    _collar = _art.Landmarks.GetCollar(sprite, _frameName);
                }
            }

            if (stride.y > 0)
            {
                _walk.Sample(stride, _paint.transform.localScale.y, pace, stance.w > 0);
            }

            Vector4 castCollar = _collar;
            float castScale = 1;
            if (isEnabled && _isMila && row != null && _frameName != row[0])
            {
                string front = row[0];
                castCollar = _art.Landmarks.GetCollar(_art.Get(front), front);
                if (stride.y > 0 && stance.w <= 0)
                {
                    castScale = _art.Hems.GetBelt(front).z / _art.Hems.GetBelt(_frameName).z;
                }
            }

            Shadow.Show(_frameName, row, forward, isEnabled, stride, stance, _walk, castCollar, castScale);

            if (sprite == _lastSprite && _lastForward == forward && _lastRow == row && isEnabled == _isEnabled &&
                _lastView == Views.Index && _paint.flipX == _isFlipped &&
                (isEnabled == false || _surface.IsCreated()))
            {
                if (_lastStride != stride || _lastStance != stance || stride.y > 0 && _walk.IsPaceChanged)
                {
                    _paint.GetPropertyBlock(_properties);
                    bool isNewStep = _lastStride.y != stride.y ||
                        Mathf.FloorToInt(_lastStride.x) != Mathf.FloorToInt(stride.x);
                    ApplyMotion(stride, forward, stance, isEnabled);
                    if (isNewStep)
                    {
                        BindFooting(row, forward, stride, isEnabled);
                    }

                    _paint.SetPropertyBlock(_properties);
                    _contact.SetPropertyBlock(_mark);
                }

                return;
            }

            _paint.GetPropertyBlock(_properties);
            ApplyMotion(stride, forward, stance, isEnabled);
            BindFooting(row, forward, stride, isEnabled);
            Vector4 profile = Vector4.zero;
            var aspect = new Vector4(sprite.rect.width / sprite.rect.height, 0, 0, 0);
            if (_isMila)
            {
                aspect.y = LensCorrection;
                if (Views.IsGunLifted(row) || row == Views.Brace || row == Views.BraceRifle)
                {
                    aspect.w = 1;
                }

                if (_frameName == "Front4")
                {
                    aspect.z = 1.027f;
                }
                else if (_frameName == "Away4")
                {
                    aspect.z = .936f;
                }

                _mark.SetFloat("_SwapFoot", aspect.z);
                Vector4 collar = _collar;
                if (_paint.flipX)
                {
                    collar.x = -collar.x;
                }

                _properties.SetVector("_MilaCollar", collar);
                _properties.SetVector("_MilaIntent", _art.Landmarks.GetFocus(_frameName));
                _properties.SetVector("_Parcel", GetParcel(sprite));
            }

            if (isEnabled)
            {
                profile = GetProfile(sprite);
                Vector4 pupils = _art.Landmarks.GetPupils(_frameName);
                _properties.SetVector("_MilaPupils", pupils);
                _surface = _sheet.GetSurface(sprite, profile, pupils);
                _properties.SetTexture("_Relief", _surface);
            }

            _properties.SetVector("_MilaBody", profile);
            _properties.SetFloat("_MilaRadius", Shadow.Radius);

            if (isEnabled && row != null)
            {
                Vector3 view = Quaternion.AngleAxis(Views.Angle, Vector3.up) * forward;
                _properties.SetVector("_MilaTurn", new Vector4(view.x, view.z, forward.x, forward.z));
                BindGrid(_art.Guides.GetRect(_frameName), view);
                _properties.SetFloat("_MilaSectors", Views.SectorsPerRadian);
            }
            else
            {
                _properties.SetVector("_MilaTurn", new Vector4(0, 0, forward.x, forward.z));
                BindGrid(Vector4.zero, Vector3.zero);
            }

            _properties.SetVector("_MilaAspects", aspect);
            _paint.SetPropertyBlock(_properties);
            _lastSprite = sprite;
            _lastView = Views.Index;
            _isFlipped = _paint.flipX;
            _lastForward = forward;
            _lastRow = row;
            _isEnabled = isEnabled;
        }

        public Vector3 CorrectProjection(Vector3 offset, Vector3 right, Vector3 forward)
        {
            if (_isMila == false)
            {
                return offset;
            }

            float side = Vector3.Dot(right, forward);
            float angle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.136f, .6f, Mathf.Abs(side)));
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.088f, .88f, offset.y));
            Vector3 tangent = right - forward * side;
            tangent /= Mathf.Sqrt(Mathf.Max(.042f, tangent.sqrMagnitude));
            return offset + (tangent - right) * (Vector3.Dot(offset, right) * angle * rise * LensCorrection);
        }

        private Vector4 GetParcel(Sprite sprite)
        {
            switch (_frameName)
            {
                case "Give":
                    return new Vector4(sprite.rect.width, sprite.rect.height, 1, 0);

                case "Scavenge":
                    return new Vector4(sprite.rect.width, sprite.rect.height, 2, 0);

                default:
                    return Vector4.zero;
            }
        }

        private void ApplyMotion(Vector4 stride, Vector3 forward, Vector4 stance, bool isEnabled)
        {
            BindSteps(stride, stance, isEnabled);
            _lastStride = stride;
            _lastStance = stance;
            _properties.SetVector("_MilaStance", stance);
            _properties.SetVector("_MilaStride", stride);
            Vector4 steps = Vector4.zero;
            if (stance.w > 0)
            {
                steps = stride;
            }

            _mark.SetVector("_MilaStride", steps);
            _mark.SetVector("_Travel", new Vector4(forward.x, forward.z, 0, 0));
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

        private Vector4 GetProfile(Sprite frame)
        {
            if (_isMila == false)
            {
                return new Vector4(frame.rect.width, frame.rect.height, 1, 5);
            }

            int kind = 1;

            switch (frame.texture.name)
            {
                case "MilaLow":
                    kind = 2;
                    break;

                case "Step":
                case "Stride":
                case "MilaStride":
                case "MilaPass":
                    kind = 3;
                    break;

                case "MilaGuard":
                    kind = 4;
                    break;
            }

            float iris = frame.rect.height * .0093f;
            return new Vector4(frame.rect.width, frame.rect.height, iris, kind);
        }
    }
}
