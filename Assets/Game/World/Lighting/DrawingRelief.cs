using UnityEngine;

namespace Landing.World
{
    public class DrawingRelief
    {
        private readonly ArtLibrary _art;
        private readonly bool _isMila;
        private readonly ReliefSheet _sheet;
        private readonly SpriteRenderer _paint;
        private readonly SpriteRenderer _contact;
        private readonly MaterialPropertyBlock _mark;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private Sprite _lastSprite;
        private string _frameName;
        private float _legAxis;
        private RenderTexture _surface;
        private Vector3 _lastForward;
        private Vector4 _lastStride;
        private Vector4 _lastStance;
        private string[] _lastRow;
        private int _lastView = -1;
        private bool _isEnabled;
        private GameObject _arms;
        private bool _isArmed;
        private Vector4 _pulse;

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

        public void AttachArms(GameObject arms)
        {
            _arms = arms;
            _arms.SetActive(false);
        }

        public void Apply(string[] row, Vector3 forward, bool isEnabled, Vector4 stride = default,
            Vector4 stance = default)
        {
            if (isEnabled == false)
            {
                stride = Vector4.zero;
            }

            Sprite sprite = _paint.sprite;

            if (sprite != _lastSprite)
            {
                _frameName = sprite.name;
                _legAxis = GetLegAxis(_frameName);
            }

            stride.w = _legAxis;
            bool isArmed = stance.w > 0;
            Shadow.Show(_frameName, row, forward, isEnabled, stride, stance);

            if (sprite == _lastSprite && _lastForward == forward && _lastRow == row && isEnabled == _isEnabled &&
                _lastView == Views.Index && isArmed == _isArmed && (isEnabled == false || _surface.IsCreated()))
            {
                if (_lastStride != stride || _lastStance != stance)
                {
                    _paint.GetPropertyBlock(_properties);
                    ApplyMotion(stride, forward, stance);
                    _paint.SetPropertyBlock(_properties);
                    _contact.SetPropertyBlock(_mark);
                }

                return;
            }

            _paint.GetPropertyBlock(_properties);
            ApplyMotion(stride, forward, stance);
            Vector4 profile = Vector4.zero;
            Vector4 seams = Vector4.zero;

            if (_isArmed != isArmed)
            {
                _arms.SetActive(isArmed);
                _isArmed = isArmed;
            }

            if (isArmed)
            {
                seams = _art.Seams.GetRect(_frameName);
                _properties.SetTexture("_MilaSeams", _art.Seams.Grid);
                _properties.SetVector("_MilaIntent", _art.Landmarks.GetFocus(_frameName));
                BindTail(sprite);
            }

            _properties.SetVector("_MilaJoints", seams);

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
            var aspect = new Vector4(sprite.rect.width / sprite.rect.height, 0, 0, 0);

            if (isEnabled && row != null)
            {
                Vector3 view = Quaternion.AngleAxis(Views.Angle, Vector3.up) * forward;
                _properties.SetVector("_MilaTurn", new Vector4(view.x, view.z, forward.x, forward.z));
                BindGrid(_art.Guides.GetRect(_frameName), view);
                _properties.SetFloat("_MilaSectors", Views.SectorsPerRadian);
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

        private float GetLegAxis(string frame)
        {
            switch (frame)
            {
                case "Front4":
                    return 1.028f;

                case "Away4":
                    return .919f;

                default:
                    return 0;
            }
        }

        private void ApplyMotion(Vector4 stride, Vector3 forward, Vector4 stance)
        {
            _lastStride = stride;
            _lastStance = stance;
            _properties.SetVector("_MilaStance", stance);
            _properties.SetVector("_MilaStride", stride);
            _mark.SetVector("_MilaStride", stride);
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

        private void BindTail(Sprite frame)
        {
            string key;
            float offset = 0;

            switch (_frameName)
            {
                case "Near1":
                case "Near3":
                    key = "Near2";
                    break;

                case "Walk1":
                case "Walk3":
                    key = "Walk2";
                    offset = -5;
                    break;

                case "Far1":
                case "Far3":
                    key = "Far2";
                    offset = 1;
                    break;

                default:
                    _properties.SetVector("_MilaTuft", Vector4.zero);
                    return;
            }

            Sprite source = _art.Get(key);
            Texture texture = source.texture;
            float width = texture.width;
            float height = texture.height;
            float scale = source.rect.height / frame.rect.height;
            float shift = source.pivot.x - scale * frame.pivot.x;
            float shiftY = offset * source.rect.height / 500;
            _properties.SetTexture("_MilaTail", texture);
            _properties.SetVector("_MilaTuft", new Vector4(frame.rect.width * scale / width,
                source.rect.height / height, (source.rect.x + shift) / width, (source.rect.y - shiftY) / height));
        }
    }
}
