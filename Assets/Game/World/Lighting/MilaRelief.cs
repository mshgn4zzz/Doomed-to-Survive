using UnityEngine;

namespace Landing.World
{
    // All coordinates refer to the drawings. No mesh, animation or map from the FBX is used.
    public sealed class MilaRelief
    {
        private readonly ArtLibrary _art;
        private readonly SpriteRenderer _paint;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private Sprite _lastSprite;
        private RenderTexture _surface;
        private Vector3 _lastForward;
        private string[] _lastRow;
        private int _lastView = -1;
        private bool _enabled;

        public MilaRelief(ArtLibrary art, SpriteRenderer paint)
        {
            _art = art;
            _paint = paint;
        }

        public DirectionalFrames Views { get; } = new DirectionalFrames();

        public void Apply(string[] row, Vector3 forward, bool enabled)
        {
            Sprite sprite = _paint.sprite;
            if (sprite == _lastSprite && _lastForward == forward && _lastRow == row && enabled == _enabled &&
                _lastView == Views.Index && (!enabled || _surface.IsCreated()))
            {
                return;
            }

            _paint.GetPropertyBlock(_properties);
            Vector4 profile = enabled ? Profile(sprite) : Vector4.zero;
            _properties.SetVector("_MilaBody", profile);
            if (enabled)
            {
                _surface = _art.Relief.Surface(sprite, profile);
                _properties.SetTexture("_Relief", _surface);
            }

            Vector4 aspect = new Vector4(sprite.rect.width / sprite.rect.height, 0, 0, 0);
            if (enabled && row != null)
            {
                Vector3 view = Quaternion.AngleAxis(Views.Angle, Vector3.up) * forward;
                _properties.SetVector("_MilaTurn", new Vector4(view.x, view.z, forward.x, forward.z));
                aspect.y = Aspect(row[0]);
                aspect.z = Aspect(row[row.Length / 2]);
                aspect.w = Aspect(row[row.Length - 1]);
                if (row != _lastRow || !_enabled)
                {
                    // Reuse PaperLight's three spare view samplers for the light-facing cutout.
                    float front = ShadowFrame(row[0], "_MilaFront", "_View45");
                    float side = ShadowFrame(row[row.Length / 2], "_MilaSide", "_View90");
                    float back = ShadowFrame(row[row.Length - 1], "_MilaBack", "_View180");
                    _properties.SetVector("_MilaPivots", new Vector4(front, side, back, 0));
                }
            }
            else
            {
                _properties.SetVector("_MilaTurn", Vector4.zero);
            }

            _properties.SetVector("_MilaAspects", aspect);
            _paint.SetPropertyBlock(_properties);
            _lastSprite = sprite;
            _lastView = Views.Index;
            _lastForward = forward;
            _lastRow = row;
            _enabled = enabled;
        }

        private float Aspect(string name)
        {
            Rect rect = _art.Get(name).rect;
            return rect.width / rect.height;
        }

        private float ShadowFrame(string name, string rectProperty, string textureProperty)
        {
            Sprite frame = _art.Get(name);
            Rect r = frame.rect;
            Texture2D texture = frame.texture;
            _properties.SetTexture(textureProperty, texture);
            _properties.SetVector(rectProperty, new Vector4(r.x / texture.width, r.y / texture.height,
                r.width / texture.width, r.height / texture.height));
            return frame.pivot.x / r.width;
        }

        // Head and torso centres in frame UVs, projected half-stance in units of height, pose.
        private static Vector4 Profile(Sprite frame)
        {
            float axis = frame.pivot.x / frame.rect.width;
            switch (frame.name)
            {
                case "Idle":
                case "Blink": return new Vector4(.53f, .53f, .052f, 1);
                case "Smile": return new Vector4(.50f, .50f, .052f, 1);
                case "Turn30": return new Vector4(.48f, .55f, .046f, 1);
                case "Turn60": return new Vector4(.48f, .56f, .031f, 1);
                case "Side": return new Vector4(.52f, .61f, 0, 1);
                case "Turn120": return new Vector4(.51f, .51f, .033f, 1);
                case "Turn150": return new Vector4(.48f, .48f, .045f, 1);
                case "Back": return new Vector4(.5f, .5f, .052f, 1);
                case "LowFront": return new Vector4(.51f, .51f, .078f, 2);
                case "LowNear": return new Vector4(.62f, .55f, .069f, 2);
                case "LowSide": return new Vector4(.60f, .49f, 0, 2);
                case "LowFar": return new Vector4(.57f, .51f, .045f, 2);
                case "LowBack": return new Vector4(.5f, .5f, .082f, 2);
            }

            if (System.Array.IndexOf(DirectionalFrames.Pistol, frame.name) >= 0 ||
                System.Array.IndexOf(DirectionalFrames.Rifle, frame.name) >= 0)
            {
                bool side = frame.name == "PistolSide" || frame.name == "RifleSide";
                return new Vector4(axis, axis, side ? .019f : .07f, 4);
            }

            if (frame.texture.name == "Step" || frame.texture.name == "Stride" ||
                frame.texture.name == "MilaStride" || frame.texture.name == "MilaPass")
            {
                float stride = frame.rect.width / frame.rect.height;
                return new Vector4(axis, axis, Mathf.Clamp((stride - .27f) * .54f, .029f, .19f), 3);
            }

            // Independent drawings (jump, prone, using an item) need their own silhouette.
            return new Vector4(axis, axis, .048f, frame.rect.width / frame.rect.height > .5f ? 5 : 1);
        }
    }
}
