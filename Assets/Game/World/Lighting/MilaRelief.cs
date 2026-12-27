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

        public MilaRelief(ArtLibrary art, SpriteRenderer paint, SpriteRenderer contact, MaterialPropertyBlock mark)
        {
            _art = art;
            _paint = paint;
            _contact = contact;
            _mark = mark;
            Shadow = new MilaShadow(art.Shadows, paint, Views);
        }

        public DirectionalFrames Views { get; } = new DirectionalFrames();
        public MilaShadow Shadow { get; }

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
                _properties.SetVector("_MilaIntent", GetFocus(_frameName));
            }

            _properties.SetVector("_MilaJoints", seams);

            if (isEnabled)
            {
                profile = GetProfile(sprite);
                Vector4 pupils = GetPupils(_frameName);
                _properties.SetVector("_MilaPupils", pupils);
                _surface = _art.Relief.GetSurface(sprite, profile, pupils);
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

        private Vector4 GetFocus(string pose)
        {
            switch (pose)
            {
                case "Idle":
                    return new Vector4(149.5f, 182.3f, 12.5f, 0);

                case "Turn30":
                    return new Vector4(128.7f, 148, 10.1f, 0);

                case "Turn60":
                    return new Vector4(135.4f, 146, 10.1f, 1);

                case "Side":
                    return new Vector4(174, 182, 11.6f, 1);

                default:
                    return Vector4.zero;
            }
        }

        private Vector4 GetPupils(string pose)
        {
            switch (pose)
            {
                case "Idle":
                    return new Vector4(124.3f, 153.7f, 172.6f, 153.6f);

                case "Smile":
                    return new Vector4(127, 151.8f, 174, 151.7f);

                case "Hi":
                    return new Vector4(132.4f, 153, 179.8f, 153);

                case "Draw":
                    return new Vector4(110.4f, 154, 157, 154);

                case "Turn30":
                    return new Vector4(108.3f, 124.5f, 145.2f, 124.9f);

                case "Turn60":
                    return new Vector4(130.7f, 124, 130.7f, 124);

                case "Side":
                    return new Vector4(172.7f, 155, 172.7f, 155);

                case "Ready":
                    return new Vector4(168.5f, 157.4f, 215.3f, 157.4f);

                case "WatchRifle":
                    return new Vector4(84, 93, 108, 93);

                case "Perch":
                    return new Vector4(119, 112.5f, 152, 107.5f);

                case "Inhale":
                    return new Vector4(93, 107, 126, 107);

                case "Wonder":
                    return new Vector4(127, 109, 158, 102);

                case "Startle":
                    return new Vector4(134, 100, 166, 100);

                case "Alarm":
                    return new Vector4(84, 95, 111.6f, 99);

                default:
                    return Vector4.zero;
            }
        }
    }
}
