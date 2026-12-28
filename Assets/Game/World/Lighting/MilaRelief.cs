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
                BindTail(sprite);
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

        private Vector4 GetFocus(string pose)
        {
            switch (pose)
            {
                case "Front1":
                    return new Vector4(80.3f, 106, 7.63f, 0);

                case "Front2":
                    return new Vector4(100.5f, 105.6f, 7.5f, 0);

                case "Front3":
                    return new Vector4(96.2f, 105.2f, 7.6f, 0);

                case "Front4":
                    return new Vector4(84.4f, 106, 7.55f, 0);

                case "Near1":
                    return new Vector4(147.1f, 110, 6.65f, 0);

                case "Near2":
                    return new Vector4(102.6f, 109.8f, 6.74f, 0);

                case "Near3":
                    return new Vector4(341.8f, 213.2f, 13.61f, 0);

                case "Near4":
                    return new Vector4(92.3f, 109.7f, 6.66f, 0);

                case "Walk1":
                    return new Vector4(242, 165.4f, 9, 1);

                case "Walk2":
                    return new Vector4(167.8f, 162, 9, 1);

                case "Walk3":
                    return new Vector4(251.4f, 164, 9.3f, 1);

                case "Walk4":
                    return new Vector4(147, 164.5f, 9, 1);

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
                case "Front1":
                    return new Vector4(65.4f, 88.3f, 95.1f, 88.3f);

                case "Front2":
                    return new Vector4(85.8f, 87.6f, 114, 87.6f);

                case "Front3":
                    return new Vector4(82, 87.8f, 110.8f, 87.8f);

                case "Front4":
                    return new Vector4(70.2f, 87.4f, 99, 87.4f);

                case "Near1":
                    return new Vector4(131, 92.9f, 158.4f, 92.9f);

                case "Near2":
                    return new Vector4(86.6f, 92, 113, 92);

                case "Near3":
                    return new Vector4(309, 179, 362.1f, 178.1f);

                case "Near4":
                    return new Vector4(75, 92.1f, 103, 92);

                case "Walk1":
                    return new Vector4(242.1f, 141.2f, 242.1f, 141.2f);

                case "Walk2":
                    return new Vector4(167, 139.5f, 167, 139.5f);

                case "Walk3":
                    return new Vector4(251, 138.6f, 251, 138.6f);

                case "Walk4":
                    return new Vector4(147.5f, 140, 147.5f, 140);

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

                case "LowFront":
                    return new Vector4(141.1f, 193.1f, 198, 193.6f);

                case "Care":
                    return new Vector4(155.1f, 164.7f, 203.8f, 159.5f);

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
