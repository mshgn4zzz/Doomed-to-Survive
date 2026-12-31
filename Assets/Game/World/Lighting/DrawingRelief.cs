using UnityEngine;

namespace Landing.World
{
    public class DrawingRelief
    {
        private readonly ArtLibrary _art;
        private readonly bool _isMila;
        private readonly ReliefSheet _sheet;
        private readonly SpriteRenderer _paint;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private Sprite _lastSprite;
        private string _frameName;
        private RenderTexture _surface;
        private Vector3 _lastForward;
        private string[] _lastRow;
        private int _lastView = -1;
        private bool _isEnabled;
        private bool _isFlipped;
        private Vector4 _pulse;

        public DrawingRelief(ArtLibrary art, SpriteRenderer paint, bool isMila)
        {
            _art = art;
            _paint = paint;
            _isMila = isMila;
            _sheet = art.GetRelief(isMila);
            Shadow = new DrawingShadow(art.GetShadows(isMila), paint, Views);
        }

        public DirectionalFrames Views { get; } = new DirectionalFrames();
        public DrawingShadow Shadow { get; }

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

        public void Apply(string[] row, Vector3 forward, bool isEnabled, bool isWalking = false)
        {
            Sprite sprite = _paint.sprite;
            if (sprite != _lastSprite)
            {
                _frameName = sprite.name;
            }

            float castScale = 1;
            if (isWalking && row != null && _frameName != row[0])
            {
                castScale = _art.Scales.Get(row[0]) / _art.Scales.Get(_frameName);
            }

            Shadow.Show(_frameName, row, forward, isEnabled, castScale);
            if (sprite == _lastSprite && _lastForward == forward && _lastRow == row && isEnabled == _isEnabled &&
                _lastView == Views.Index && _paint.flipX == _isFlipped &&
                (isEnabled == false || _surface.IsCreated()))
            {
                return;
            }

            _paint.GetPropertyBlock(_properties);
            Vector4 profile = Vector4.zero;
            var aspect = new Vector4(sprite.rect.width / sprite.rect.height, 0, 0, 0);
            if (_isMila)
            {
                aspect.y = 1;
                _properties.SetVector("_PaperFront", _art.Landmarks.GetForeground(_frameName));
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

            _properties.SetVector("_MilaAspects", aspect);
            _paint.SetPropertyBlock(_properties);
            _lastSprite = sprite;
            _lastView = Views.Index;
            _isFlipped = _paint.flipX;
            _lastForward = forward;
            _lastRow = row;
            _isEnabled = isEnabled;
        }

        public Vector3 GetDrawingRight(Vector3 right, Vector3 forward)
        {
            if (_isMila == false)
            {
                return right;
            }

            Vector3 tangent = Vector3.Cross(Vector3.up, forward);
            if (tangent.sqrMagnitude < .0001f)
            {
                return right;
            }

            tangent.Normalize();
            if (Vector3.Dot(right, tangent) < 0)
            {
                tangent = -tangent;
            }

            float side = Mathf.Abs(Vector3.Dot(right, forward));
            float angle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.136f, .6f, side));
            return Vector3.Lerp(right, tangent, angle).normalized;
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
