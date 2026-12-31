using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class InkLimb
    {
        private const float HarnessDepth = -.213f;
        private readonly GesturePage _page;
        private readonly Transform _stage;
        private readonly SpriteRenderer _source;
        private readonly SpriteRenderer _upper;
        private readonly SpriteRenderer _forearm;
        private readonly SpriteRenderer _palm;
        private readonly SpriteRenderer _fingers;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly float _side;
        private readonly DrawnElbow _elbow;
        private Vector3 _eye;
        private float _size;
        private float _direction;
        private float _elapsed = -1;
        private Color _outline;
        private Vector4 _sheet;
        private Vector4 _print;
        private Texture _relief;

        public InkLimb(GesturePage page, Transform stage, SpriteRenderer source, float side)
        {
            _page = page;
            _source = source;
            _side = side;
            _elbow = new DrawnElbow(side);
            var name = "Right";
            if (side > 0)
            {
                name = "Left";
            }

            _stage = new GameObject(name + " • ink").transform;
            _stage.SetParent(stage, false);
            _upper = Create("From cuff", 2);
            _forearm = Create("Forearm", 3);
            _palm = Create("Palm", 1);
            _palm.shadowCastingMode = ShadowCastingMode.Off;
            _fingers = Create("Fingers", 1);
        }

        public Vector3 Wrist { get; private set; }
        public Vector3 Elbow => _forearm.transform.localPosition;

        public void Place(InkGesture act, Vector3 shoulder, Vector3 seam, Vector3 viewer,
            float height, float elapsed)
        {
            WristPose pose = act.Right;
            float reach = act.Reach;
            if (_side > 0)
            {
                pose = act.Left;
                reach = act.Support;
            }

            if (reach <= 0)
            {
                Release();
                _stage.gameObject.SetActive(false);
                return;
            }

            _stage.gameObject.SetActive(true);
            _source.GetPropertyBlock(_properties);
            _outline = _properties.GetColor("_Highlight");
            if (_outline.a > 0)
            {
                Sprite body = _source.sprite;
                _relief = _properties.GetTexture("_Relief");
                _sheet = _source.transform.position;
                _sheet.w = _source.transform.lossyScale.y;
                _print.x = body.rect.height / body.rect.width;
                if (_source.flipX)
                {
                    _print.x = -_print.x;
                }

                _print.y = body.pivot.x / body.rect.width;
            }

            _size = height;
            _eye = viewer;
            Vector3 touch = pose.Contact;
            float near = GetFrontDepth(touch, pose.Radius);
            float far = touch.z + pose.Radius + .003f;
            Vector3 centre = Project(touch, 0);
            float distance = Mathf.Clamp(1 - touch.z / Mathf.Min(-.2f, _eye.z), .44f, 1.28f);
            float handScale = .875f * height * Mathf.Lerp(1, 1 / distance, .198f);
            Vector3 socket = _page.GetSocket(pose.Drawing);
            socket.x *= -_side;
            Vector3 offset = GetFingerOffset(pose);
            Vector3 basePoint = (socket + offset) * (.002f * handScale);
            Quaternion spin = Quaternion.AngleAxis(-_side * pose.Angle, Vector3.forward);
            Vector3 hint = -(spin * basePoint.normalized);
            float room = act.GetArmRoom(_side) * Mathf.SmoothStep(0, 1, reach);
            Vector3 hinge;
            float depth;
            float underSleeve = -.024f;
            if (act is ShelfGrip)
            {
                underSleeve = .031f;
            }

            if (act is ShelfGrip shelf && shelf.IsProfile)
            {
                underSleeve = -.033f;
                if (shelf.IsGathering)
                {
                    underSleeve = -.106f;
                }

                if (shelf.IsFar || shelf.View.Drawing == "LowBack")
                {
                    underSleeve = .123f;
                }

                hinge = shelf.Hinge;
                depth = shelf.ElbowDepth;
                _elbow.Reset();
            }
            else
            {
                hinge = _elbow.Solve(shoulder, seam, touch, _eye, _size, act.Spread, basePoint.magnitude,
                    hint, pose.Alignment, room, elapsed, act.SleeveLift);
                depth = _elbow.Depth;
            }

            Vector3 lower = centre - hinge;
            float facing = Mathf.Atan2(lower.y, -_side * lower.x) * Mathf.Rad2Deg;
            float preferred = Mathf.Atan2(hint.y, -_side * hint.x) * Mathf.Rad2Deg;
            float extent = Mathf.InverseLerp(.035f, .172f, lower.magnitude - basePoint.magnitude);
            float bend = Mathf.Lerp(1, 13 + 6 * pose.Alignment, extent);
            float bearing = facing + Mathf.Clamp(Mathf.DeltaAngle(facing, preferred), -bend, bend);
            if (_elapsed >= 0 && elapsed >= _elapsed)
            {
                float rate = 628 * (elapsed - _elapsed);
                float limited = Mathf.MoveTowardsAngle(_direction, bearing, rate);
                float turn = Mathf.Lerp(4, 18, extent);
                bearing = facing + Mathf.Clamp(Mathf.DeltaAngle(facing, limited), -turn, turn);
            }

            _direction = bearing;
            _elapsed = elapsed;
            spin *= Quaternion.AngleAxis(-_side * (bearing - preferred), Vector3.forward);
            float target = Mathf.Max(.0001f, basePoint.magnitude);
            float available = Mathf.Max(0, lower.magnitude - .014f) / target;
            float compression = Mathf.Clamp(lower.magnitude / (target + .079f), .81f, 1);
            compression = Mathf.Min(compression, Mathf.Max(.57f, available));
            handScale *= compression;
            Vector3 wrist = centre + spin * (basePoint * compression);
            Vector3 palm = centre + spin * (offset * (.002f * handScale));
            Vector3 cuff = Project(seam, 0);
            float plane = near + .0021f;
            if (act is ShelfGrip reaching && (reaching.IsFar || reaching.View.Drawing == "LowBack"))
            {
                plane = Mathf.Max(.074f, plane);
            }

            Wrist = Project(wrist, plane);
            float width = handScale / height;
            float knuckle = 10.1f;
            float extension = .17f;
            if (pose.Drawing == GripDrawing.Rest)
            {
                extension = .812f;
                knuckle = 7.94f;
            }
            else if (pose.Drawing == GripDrawing.Spread || pose.Drawing == GripDrawing.Loose)
            {
                extension = .36f;
            }
            else if (pose.Drawing == GripDrawing.Trace)
            {
                knuckle = 6.62f;
                extension = .038f;
            }

            Vector4 arm = GetShadowPoint(Vector3.Lerp(shoulder, seam, .28f), 11.7f);
            Vector4 joint = GetShadowPoint(Project(hinge, depth), 9.02f);
            Vector4 hand = GetShadowPoint(Project(wrist, Mathf.Lerp(touch.z, depth, .127f)), 6.68f * width);
            Vector4 tip = GetShadowPoint(Project(palm + (palm - wrist) * extension, touch.z), knuckle * width);
            DrawContour(_upper, cuff, hinge, wrist, underSleeve, width, 0, arm, joint);
            DrawContour(_forearm, cuff, hinge, wrist, plane, width, act.GetWrap(_side), joint, hand);
            Sprite rear = _page.GetRear(pose.Drawing);
            _palm.enabled = rear != null;
            if (rear != null)
            {
                DrawHand(_palm, rear, palm, spin, far, handScale, wrist);
            }

            DrawHand(_fingers, _page.GetFront(pose.Drawing), palm, spin, near, handScale, wrist);
            _fingers.GetPropertyBlock(_properties);
            Cast(_fingers, hand, tip);
        }

        public Matrix4x4 GetContactShade()
        {
            if (_stage.gameObject.activeSelf == false || _fingers.sprite == null)
            {
                return Matrix4x4.zero;
            }

            Sprite ink = _fingers.sprite;
            float size = ink.texture.width;
            Vector2 origin = (ink.rect.min + ink.pivot) / size;
            Vector2 tile = ink.rect.center / size;
            Matrix4x4 shade = _fingers.transform.worldToLocalMatrix;
            shade.SetRow(3, new Vector4(origin.x, origin.y, tile.x, tile.y));
            return shade;
        }

        public void Release()
        {
            _elapsed = -1;
            _elbow.Reset();
        }

        private Vector3 GetFingerOffset(WristPose pose)
        {
            float shift = pose.Pointing;
            if (pose.Drawing == GripDrawing.Trace)
            {
                shift--;
            }

            Vector3 finger = _page.GetSocket(GripDrawing.Trace) - _page.GetSocket(GripDrawing.Brush);
            finger.x *= -_side;
            return finger * shift;
        }

        private float GetFrontDepth(Vector3 touch, float radius)
        {
            float near = touch.z - radius - .012f;
            if (_source.sprite.name == "LowBack" || _source.sprite.name == "LowFar" && touch.z > .044f ||
                _source.sprite.name == "Back" ||
                touch.z > .037f && (_source.sprite.name == "Turn120" || _source.sprite.name == "Turn150"))
            {
                return Mathf.Max(.037f, near);
            }

            return Mathf.Min(near, HarnessDepth);
        }

        private SpriteRenderer Create(string name, int order)
        {
            var owner = new GameObject(name);
            owner.layer = _source.gameObject.layer;
            owner.transform.SetParent(_stage, false);
            var paint = owner.AddComponent<SpriteRenderer>();
            paint.sharedMaterial = _page.Strokes;
            paint.shadowCastingMode = ShadowCastingMode.On;
            paint.receiveShadows = true;
            _properties.SetVector("_MilaBody", new Vector4(0, 0, 0, 1));
            _properties.SetFloat("_MilaInkArm", order);
            _properties.SetVector("_MilaJoint", new Vector4(-4, -2, .027f, .049f));
            paint.SetPropertyBlock(_properties);
            return paint;
        }

        private Vector3 Project(Vector3 point, float depth)
        {
            Vector3 ray = point - _eye;
            return _eye + ray * ((depth - _eye.z) / Mathf.Max(.06f, ray.z));
        }

        private float GetScale(float depth)
        {
            return (depth - _eye.z) / Mathf.Max(.06f, -_eye.z);
        }

        private Vector4 GetShadowPoint(Vector3 position, float width)
        {
            Vector4 mark = _stage.TransformPoint(position);
            mark.w = width * .002f * _size;
            return mark;
        }

        private void Cast(SpriteRenderer surface, Vector4 start, Vector4 end)
        {
            _properties.SetVector("_CastRoot", start);
            _properties.SetVector("_CastTip", end);
            surface.SetPropertyBlock(_properties);
        }

        private void DrawContour(SpriteRenderer layer, Vector3 seam, Vector3 elbow, Vector3 wrist,
            float depth, float width, float wrap, Vector4 start, Vector4 end)
        {
            Vector3 anchor = elbow;
            if (layer == _upper)
            {
                anchor = seam;
            }

            Vector3 top = (seam - elbow) * (500 / _size);
            Vector3 fore = (wrist - elbow) * (500 / _size);
            float scale = _size * GetScale(depth);
            layer.sprite = _page.Canvas;
            layer.color = _source.color;
            layer.transform.localPosition = Project(anchor, depth);
            layer.transform.localScale = new Vector3(scale, scale, 1);
            layer.GetPropertyBlock(_properties);
            _properties.SetVector("_InkHinge", new Vector4(top.x, top.y, fore.x, fore.y));
            _properties.SetFloat("_InkWrap", wrap);
            _properties.SetVector("_InkCuff", new Vector4(_side, width, top.magnitude, fore.magnitude));
            SetEdge();
            Cast(layer, start, end);
        }

        private void SetEdge()
        {
            _properties.SetColor("_Highlight", _outline);
            if (_outline.a <= 0)
            {
                return;
            }

            _properties.SetVector("_InkSheet", _sheet);
            _properties.SetVector("_InkPrint", _print);
            if (_relief != null)
            {
                _properties.SetTexture("_Relief", _relief);
            }
        }

        private void DrawHand(SpriteRenderer layer, Sprite drawing, Vector3 position, Quaternion spin,
            float depth, float width, Vector3 wrist)
        {
            if (layer.sprite != drawing)
            {
                layer.sprite = drawing;
            }

            float scale = width * GetScale(depth);
            layer.color = _source.color;
            layer.transform.SetLocalPositionAndRotation(Project(position, depth), spin);
            layer.transform.localScale = new Vector3(-_side * scale, scale, 1);
            layer.GetPropertyBlock(_properties);
            if (_outline.a > 0)
            {
                Vector3 root = Quaternion.Inverse(spin) * (wrist - position);
                _print.z = -_side * root.x * 500 / width;
                _print.w = root.y * 500 / width;
            }

            SetEdge();
            layer.SetPropertyBlock(_properties);
        }
    }
}
