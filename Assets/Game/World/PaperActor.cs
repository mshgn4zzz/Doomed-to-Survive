using Evening;
using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class PaperActor
    {
        private readonly ArtLibrary _art;
        private readonly SpriteRenderer _paint;
        private readonly SpriteRenderer _contact;
        private readonly MaterialPropertyBlock _mark = new MaterialPropertyBlock();
        private readonly SpriteShadowCaster _shadow;
        private readonly MaterialPropertyBlock _ink = new MaterialPropertyBlock();
        private readonly float _height;
        private readonly DrawingRelief _relief;
        private readonly MilaFace _face;
        private string _current;
        private Transform _arms;
        private float _flash;
        private InkBend _bend;
        private Transform _observer;

        public PaperActor(ArtLibrary art, Transform parent, float height, string frame, bool isMila = false)
        {
            _art = art;
            _height = height;
            var child = new GameObject("Ink");
            child.transform.SetParent(parent, false);
            _paint = child.AddComponent<SpriteRenderer>();
            var mark = new GameObject("Contact");
            mark.transform.SetParent(parent, false);
            _contact = mark.AddComponent<SpriteRenderer>();
            _contact.sharedMaterial = art.Contact;
            _relief = new DrawingRelief(art, _paint, _contact, _mark, isMila);
            if (isMila)
            {
                _face = new MilaFace(art, _paint);
                _mark.SetFloat("_SoleWeight", 1);
            }

            _shadow = child.AddComponent<SpriteShadowCaster>();
            Show(frame);
        }

        public Transform Pivot => _paint.transform;
        public SpriteRenderer Surface => _paint;
        public string Current => _current;
        public Vector3 Heading { get; private set; }
        public Vector4 Stride { get; private set; }
        public Vector4 Stance { get; private set; }
        public bool IsSpeaking => _face != null && _face.IsSpeaking;
        public bool IsExpressive => _face != null && _face.IsApplied;
        public DirectionalFrames Views => _relief.Views;

        public void AttachArms(GameObject arms)
        {
            _arms = arms.transform;
            _relief.AttachArms(arms);
        }

        public void SetFootOffset(Vector3 shift)
        {
            Pivot.localPosition = shift;
            _contact.transform.localPosition = shift;
            if (_arms != null)
            {
                _arms.localPosition = shift;
            }
        }

        public void ObserveFrom(Transform eye)
        {
            _observer = eye;
            _relief.Shadow.ObserveFrom(eye);
        }

        public void Show(string frame, bool isFlipped = false, float factor = 1)
        {
            _face?.Clear();
            SetFrame(frame, isFlipped, factor);
            Heading = Vector3.zero;
            Stride = Vector4.zero;
            Stance = Vector4.zero;
            _relief.Apply(null, Vector3.zero, true);
        }

        public void ShowExpression(string frame, Mood mood, float mouth, bool isBlinking, float seconds,
            bool isListening)
        {
            SetFrame(frame, false, 1);
            Heading = Vector3.zero;
            Stride = Vector4.zero;
            Stance = Vector4.zero;
            _relief.Apply(null, Vector3.zero, true);
            _face.Pose(mood, mouth, isBlinking, seconds, isListening);
        }

        public void Flinch(Vector4 pulse)
        {
            _bend = new InkBend(pulse);
            _relief.Flinch(pulse);
        }

        public void React(Mood mood, float mouth, float seconds, bool isBlinking = false, bool isListening = false)
        {
            _face.Pose(mood, mouth, isBlinking, seconds, isListening);
        }

        public void ShowDirection(string[] row, Vector3 forward, Vector3 observer, float factor = 1,
            string expression = null, bool isRelief = true, Vector4 stride = default, Vector4 stance = default)
        {
            _face?.Clear();
            forward.y = 0;
            if (forward.sqrMagnitude < .0001f)
            {
                forward = Vector3.back;
            }

            forward.Normalize();
            Views.Select(row, forward, observer - Pivot.position);
            string frame = row[Views.Column];

            if (Views.Index == 0 && expression != null)
            {
                frame = expression;
            }

            SetFrame(frame, Views.IsMirrored, factor);
            if (stride.y > 0)
            {
                stride.z = Views.Column;
            }

            Heading = forward;
            Stride = stride;
            Stance = stance;
            _relief.Apply(row, forward, isRelief, stride, stance);
        }

        private void SetFrame(string frame, bool isFlipped, float factor)
        {
            if (_current != frame)
            {
                Sprite sprite = _art.Get(frame);
                _relief.Prepare(sprite);

                _paint.sprite = sprite;
                _contact.sprite = sprite;
                Rect rect = sprite.rect;
                float width = sprite.texture.width;
                float height = sprite.texture.height;
                _mark.SetVector("_Rect", new Vector4(rect.x / width, rect.y / height, rect.width / width,
                    rect.height / height));
                _contact.SetPropertyBlock(_mark);
                _current = frame;
            }

            _paint.flipX = isFlipped;
            _contact.flipX = isFlipped;
            _contact.transform.localScale = Vector3.one * (_height * factor);
            Pivot.localScale = Vector3.one * (_height * factor);
        }

        public Vector3 GetSightPoint()
        {
            float height = _art.GetSightHeight(_current);
            Vector2 offset = _bend.GetOffset(height);
            Vector3 right = Vector3.right;
            if (_observer != null)
            {
                right = Vector3.Cross(Vector3.up, Pivot.position - _observer.position).normalized;
            }

            return Pivot.position + (Vector3.up * (height + offset.y) + right * offset.x) * Pivot.lossyScale.y;
        }

        public bool TryIntersect(Ray ray, float reach, out Vector3 contact)
        {
            contact = default;
            Vector3 offset = Pivot.position - ray.origin;
            Vector3 axis = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            float approach = Vector3.Dot(ray.direction, axis);

            if (approach <= .0001f)
            {
                return false;
            }

            float distance = Vector3.Dot(offset, axis) / approach;

            if (distance > reach)
            {
                return false;
            }

            Vector3 hit = ray.GetPoint(distance);
            Vector3 delta = hit - Pivot.position;
            float side = Vector3.Dot(delta, Vector3.Cross(Vector3.up, axis));

            if (_paint.flipX)
            {
                side = -side;
            }

            Sprite sprite = _paint.sprite;
            Vector3 scale = Pivot.lossyScale;
            Vector2 pivot = sprite.pivot;
            Rect rect = sprite.rect;
            Vector2 projected = new Vector2(side / scale.x, delta.y / scale.y);
            Vector2 source = _bend.GetDrawingPoint(projected);
            float x = pivot.x + source.x * sprite.pixelsPerUnit;
            float y = pivot.y + source.y * sprite.pixelsPerUnit;

            if (x < 0 || y < 0 || x >= rect.width || y >= rect.height)
            {
                return false;
            }

            Color pixel = sprite.texture.GetPixel((int)(rect.x + x), (int)(rect.y + y));

            if (pixel.a < _shadow.Cutoff)
            {
                return false;
            }

            contact = hit;
            return true;
        }

        public void Highlight(Color ink)
        {
            _paint.GetPropertyBlock(_ink);
            _ink.SetColor("_Highlight", ink);
            _paint.SetPropertyBlock(_ink);
        }

        public void IlluminateWound(float strength)
        {
            Vector3 point = GetSightPoint();
            var emission = new Vector4(point.x, point.y, point.z, strength);
            _paint.GetPropertyBlock(_ink);
            _ink.SetVector("_Wound", emission);
            _paint.SetPropertyBlock(_ink);
        }

        public void Flash()
        {
            _flash = .135f;
        }

        public void Tick(float seconds)
        {
            if (_flash <= 0)
            {
                return;
            }

            _flash = Mathf.Max(0, _flash - seconds);
            _paint.color = Color.Lerp(Color.white, new Color(1.7f, .26f, .19f), _flash / .135f);
        }
    }
}
