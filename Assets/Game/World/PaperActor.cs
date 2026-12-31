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
        private IHandAction _equipment;
        private float _flash;
        private InkBend _bend;
        private bool _isReaching;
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

        public void AttachEquipment(IHandAction equipment)
        {
            _equipment = equipment;
        }

        public void SetFootOffset(Vector3 shift)
        {
            Pivot.localPosition = shift;
            _contact.transform.localPosition = shift;
        }

        public void ShowReach(float depth, float lift)
        {
            _paint.GetPropertyBlock(_ink);
            _ink.SetVector("_MilaReach", new Vector4(depth, lift, 1, 0));
            _paint.SetPropertyBlock(_ink);
            _isReaching = true;
        }

        public void ObserveFrom(Transform eye)
        {
            _observer = eye;
            _relief.Shadow.ObserveFrom(eye);
        }

        public float PoseScale => Pivot.localScale.y / _height;

        public void Show(string frame, bool isFlipped = false, float factor = 1)
        {
            ShowPose(frame, isFlipped, factor, Vector3.zero, Vector4.zero);
        }

        public void ShowPose(string frame, bool isFlipped, float factor, Vector3 forward, Vector4 stance,
            bool isRelief = true, bool isCup = false, Vector4 stride = default, MilaPace pace = default)
        {
            _face?.Clear();
            SetFrame(frame, isFlipped, factor, stance.w > 0, isCup);
            Heading = forward;
            Stride = stride;
            Stance = stance;
            _relief.Apply(null, forward, isRelief, stride, stance, pace);
        }

        public void ShowExpression(string frame, Mood mood, float mouth, bool isBlinking, float seconds,
            bool isListening)
        {
            Show(frame);
            _face.Pose(mood, mouth, isBlinking, seconds, isListening);
        }

        public void SetHandsFree(bool isRightFree, bool isLeftFree)
        {
            _relief.Shadow.SetHandsFree(isRightFree, isLeftFree);
        }

        public void ShowGesture(InkGesture act, float mouth, float seconds)
        {
            _face.Pose(act.Feeling, mouth, act.IsBlinking, seconds, false);
            _face.SetReaction(act);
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
            string expression = null, bool isRelief = true, Vector4 stride = default, Vector4 stance = default,
            string[] opposite = null, MilaPace pace = default)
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
            if (Views.IsMirrored && opposite != null)
            {
                frame = opposite[Views.Column];
            }

            if (Views.Index == 0 && expression != null && frame != expression)
            {
                frame = expression;
                row = null;
            }

            if (stride.y > 0 && stance.w <= 0)
            {
                factor *= _art.Hems.GetBelt(frame).z;
            }

            SetFrame(frame, Views.IsMirrored, factor, stance.w > 0, false);
            if (stride.y > 0)
            {
                stride.z = Views.Column;
            }

            Heading = forward;
            Stride = stride;
            Stance = stance;
            _relief.Apply(row, forward, isRelief, stride, stance, pace);
        }

        private void SetFrame(string frame, bool isFlipped, float factor, bool isHandling, bool isCup)
        {
            if (_isReaching)
            {
                _paint.GetPropertyBlock(_ink);
                _ink.SetVector("_MilaReach", Vector4.zero);
                _paint.SetPropertyBlock(_ink);
                _isReaching = false;
            }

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

            if (isHandling == false)
            {
                _equipment?.Hide();
            }

            _face?.SetCup(isCup);
            _paint.flipX = isFlipped;
            _contact.flipX = isFlipped;
            _contact.transform.localScale = Vector3.one * (_height * factor);
            Pivot.localScale = Vector3.one * (_height * factor);
        }

        public Vector4 GetHips()
        {
            return _relief.Walk.Hips;
        }

        public Vector3 GetPaintPoint(float x, float y, float depth = 0, bool isAnchored = false)
        {
            Sprite sprite = _paint.sprite;
            float altitude = 1 - y / sprite.rect.height;
            float side = (x - sprite.pivot.x) / sprite.pixelsPerUnit;
            var pointOnPage = new Vector2(side, altitude);
            Vector2 painted = _relief.FitPortrait(pointOnPage);
            float reach = side;
            side = painted.x;
            if (_paint.flipX)
            {
                side = -side;
            }

            Vector3 view = Vector3.ProjectOnPlane(_observer.position - Pivot.position, Vector3.up).normalized;
            if (view.sqrMagnitude < .0001f)
            {
                view = Vector3.back;
            }

            Vector3 right = Vector3.Cross(view, Vector3.up);
            Vector2 bend = _bend.GetOffset(altitude);
            Vector3 point = right * (side + bend.x) + Vector3.up * (painted.y + bend.y);
            if (Stride.y > 0 && Stance.w > 0)
            {
                Vector4 belt = _art.Hems.GetBelt(_current);
                Vector4 hips = GetHips();
                float lateral = (x - belt.x * sprite.rect.width) / sprite.pixelsPerUnit;
                if (_paint.flipX)
                {
                    lateral = -lateral;
                }

                float across = Vector3.Dot(view, Heading);
                float rise = (altitude - belt.y) * belt.z;
                if (Stride.y > 1.5f)
                {
                    rise -= .023f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.034f, .349f, rise));
                }

                float horizontal = hips.x * across + hips.z * Vector3.Dot(right, Heading);
                horizontal += (lateral + bend.x) * belt.z;
                point = right * horizontal + Vector3.up * (hips.y + rise + bend.y * belt.z);
                point *= hips.w;
            }

            float low = 0;
            if (Stance.w < .86f || Stance.w > 2.5f && Stance.w < 3.5f)
            {
                low = 1;
            }

            float shoulder = Mathf.InverseLerp(.474f - .18f * low, .704f - .13f * low, altitude);
            float head = Mathf.InverseLerp(.562f - .118f * low, .752f - .132f * low, altitude);
            shoulder = Mathf.SmoothStep(0, 1, shoulder);
            head = Mathf.SmoothStep(0, 1, head);
            point += Heading * (Stance.x * shoulder);
            point.y += Stance.y * shoulder;
            if (Stance.w > 3.5f)
            {
                float extension = Mathf.InverseLerp(.151f, .29f, reach);
                float above = Mathf.InverseLerp(.489f, .639f, altitude);
                point.y += Stance.z * extension * Mathf.SmoothStep(0, 1, above);
            }
            else
            {
                point += Heading * (Stance.z * head);
                point.y -= .52f * Stance.z * head;
            }

            Vector3 position = point * Pivot.lossyScale.y;
            if (isAnchored == false)
            {
                position = _relief.CorrectProjection(position, right, _observer.forward);
            }

            return Pivot.position + position + view * depth;
        }

        public Vector3 GetMuzzle(float x, float y, float depth)
        {
            Vector3 point = GetPaintPoint(x, y);
            Vector3 toEye = _observer.position - point;
            float range = Mathf.Max(.12f, Vector3.ProjectOnPlane(toEye, Vector3.up).magnitude);
            return point + toEye * Mathf.Min(.41f, depth / range);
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
