using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class InkLimb
    {
        private const float Humerus = .147f;
        private const float Radius = .126f;
        private const float HolsterDepth = -.126f;
        private readonly GesturePage _page;
        private readonly Transform _stage;
        private readonly SpriteRenderer _source;
        private readonly SpriteRenderer _upper;
        private readonly SpriteRenderer _forearm;
        private readonly SpriteRenderer _palm;
        private readonly SpriteRenderer _fingers;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly float _side;
        private Vector3 _eye;
        private Vector3 _elbow;
        private float _size;
        private float _alignment;
        private float _direction;
        private float _bend;
        private float _elapsed = -1;

        public InkLimb(GesturePage page, Transform stage, SpriteRenderer source, float side)
        {
            _page = page;
            _source = source;
            _side = side;
            var name = "Right";
            if (side > 0)
            {
                name = "Left";
            }

            _stage = new GameObject(name + " • ink").transform;
            _stage.SetParent(stage, false);
            _upper = Create("From cuff", new Vector4(23, 0, .026f, .09f));
            _forearm = Create("Forearm", new Vector4(23, 0, .018f, .099f));
            _palm = Create("Palm", new Vector4(-5, -2, .036f, .067f));
            _fingers = Create("Fingers", new Vector4(-5, -2, .036f, .067f));
        }

        public void Place(WristPose pose, Vector3 shoulder, Vector3 seam, Vector3 viewer, float height,
            float open, float elapsed)
        {
            _size = height;
            _alignment = pose.Alignment;
            _eye = viewer;
            Vector3 touch = pose.Contact;
            float near = GetFrontDepth(touch, pose.Radius);
            float far = touch.z + pose.Radius + .003f;
            float handScale = _size * .939f * Compensate(near);
            Vector3 palm = Project(touch, near);
            Vector3 socket = _page.GetSocket(pose.Drawing);
            Vector3 offset = GetFingerOffset(pose);
            socket.x *= -_side;
            Vector3 guided = (socket + offset) * (.002f * handScale);
            float raise = -_side * pose.Angle;
            Quaternion preferred = Quaternion.AngleAxis(raise, Vector3.forward);
            Vector3 relaxed = palm + preferred * guided;
            _elbow = Solve(shoulder, seam, relaxed, open);
            Quaternion angle = TurnWrist(seam, palm, relaxed, raise, elapsed);
            Vector3 basePoint = palm + angle * guided;
            palm += angle * (offset * (.002f * handScale));
            Vector3 wrist = Project(basePoint, touch.z + .37f * pose.Radius);
            float upperDepth = .038f;
            float lowerDepth = Mathf.Min(.081f, near + .0034f);
            Vector3 start = Project(seam, upperDepth);
            start.y += .015f;
            Vector3 hinge = Project(_elbow, upperDepth);
            Vector3 joint = Project(_elbow, lowerDepth);
            Vector3 end = Project(wrist, lowerDepth);
            Vector3 blend = Project(Vector3.Lerp(basePoint, palm, .25f), lowerDepth);
            end = Vector3.Lerp(end, blend, .58f);

            Link(_upper, start, hinge, _page.Upper, 52.84f);
            Link(_forearm, joint, end, _page.Lower, 61);
            Sprite rear = _page.GetRear(pose.Drawing);
            _palm.enabled = rear != null;
            if (rear != null)
            {
                Vector3 farPoint = Project(palm, far);
                float width = _size * .939f * Compensate(far);
                Draw(_palm, rear, farPoint, angle, -_side * width, width);
            }

            Sprite face = _page.GetFront(pose.Drawing);
            Draw(_fingers, face, palm, angle, -_side * handScale, handScale);
            Join(_forearm, _upper, 7);
            Join(_fingers, _forearm, -7);
        }

        public void Release()
        {
            _elapsed = -1;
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
            float depth = touch.z - radius - .006f;
            if (_side > 0 || depth < HolsterDepth)
            {
                return depth;
            }

            float hip = Mathf.InverseLerp(-.052f, -.142f, touch.x);
            float drop = Mathf.InverseLerp(-.026f, -.136f, touch.y);
            float outside = Mathf.InverseLerp(.168f, .059f, touch.z);
            return Mathf.SmoothStep(depth, HolsterDepth, hip * drop * outside);
        }

        private void Join(SpriteRenderer front, SpriteRenderer back, float edge)
        {
            Sprite sheet = back.sprite;
            Rect area = sheet.rect;
            var size = new Vector2(sheet.texture.width, sheet.texture.height);
            Vector2 origin = area.position + sheet.pivot;
            Vector2 at = MapTo(back.transform, front.transform, Vector2.zero) * sheet.pixelsPerUnit + origin;
            Vector2 right = MapTo(back.transform, front.transform, Vector2.right) * sheet.pixelsPerUnit + origin;
            Vector2 up = MapTo(back.transform, front.transform, Vector2.up) * sheet.pixelsPerUnit + origin;
            right = (right - at) / (size * 500);
            up = (up - at) / (size * 500);
            at /= size;
            front.GetPropertyBlock(_properties);
            _properties.SetVector("_MilaOverlapX", new Vector4(right.x, up.x, at.x, edge));
            _properties.SetVector("_MilaOverlapY", new Vector4(right.y, up.y, at.y, 1));
            _properties.SetVector("_MilaArm", new Vector4(area.xMin / size.x, area.yMin / size.y,
                area.xMax / size.x, area.yMax / size.y));
            front.SetPropertyBlock(_properties);
        }

        private Vector2 MapTo(Transform rear, Transform front, Vector2 offset)
        {
            Vector3 at = front.localPosition + front.localRotation * Vector3.Scale(offset, front.localScale);
            Vector3 other = Project(at, rear.localPosition.z);
            Vector3 local = Quaternion.Inverse(rear.localRotation) * (other - rear.localPosition);
            return new Vector2(local.x / rear.localScale.x, local.y / rear.localScale.y);
        }

        private SpriteRenderer Create(string name, Vector4 dome)
        {
            var owner = new GameObject(name);
            owner.layer = _source.gameObject.layer;
            owner.transform.SetParent(_stage, false);
            var paint = owner.AddComponent<SpriteRenderer>();
            paint.sharedMaterial = _source.sharedMaterial;
            paint.shadowCastingMode = ShadowCastingMode.On;
            paint.receiveShadows = true;
            _properties.SetVector("_MilaBody", new Vector4(0, 0, 0, 1));
            _properties.SetFloat("_MilaInkArm", 1);
            _properties.SetVector("_MilaJoint", dome);
            paint.SetPropertyBlock(_properties);
            return paint;
        }

        private float Compensate(float depth)
        {
            float ratio = 1 - depth / Mathf.Min(-.2f, _eye.z);
            return Mathf.Lerp(1, Mathf.Clamp(ratio, .56f, 1.073f), .623f);
        }

        private Quaternion TurnWrist(Vector3 seam, Vector3 palm, Vector3 rest, float angle, float elapsed)
        {
            Vector3 start = Project(seam, 0);
            Vector3 joint = Project(_elbow, 0);
            Vector3 touch = Project(palm, 0);
            Vector3 hand = touch - Project(rest, 0);
            float reach = hand.magnitude;
            Vector3 hint = hand.normalized;
            float aim = Mathf.Atan2(hand.y, -_side * hand.x) * Mathf.Rad2Deg;
            float limit = 180;
            if (_elapsed >= 0 && elapsed >= _elapsed)
            {
                limit = Mathf.Min(180, 711 * (elapsed - _elapsed));
            }
            else
            {
                _direction = Mathf.Clamp(aim, -126, 116);
                _bend = 0;
            }

            Vector3 target = touch - joint;
            Vector3 radial = touch - start;
            float goal = FindHeading(target, radial, hint, reach);
            float choice = Mathf.MoveTowards(_direction, goal, limit);
            Vector3 unit = Bearing(choice);
            float extension = (radial - unit * GetExtent(target, radial, unit, reach)).magnitude;
            float strain = Mathf.InverseLerp(.158f, .271f, extension);
            choice = Mathf.MoveTowards(choice, goal, limit * strain * .47f);
            float length = GetExtent(target, radial, Bearing(choice), reach);
            _elapsed = elapsed;
            _direction = choice;
            _elbow = Project(touch - Bearing(choice) * length, _elbow.z);
            float freedom = Mathf.Lerp(4, 22, Mathf.InverseLerp(.037f, .203f, length - reach));
            float change = choice - aim;
            float curl = Mathf.Clamp(change, -freedom, freedom);
            _bend = Mathf.Clamp(Mathf.MoveTowards(_bend, curl, limit * .222f), -freedom, freedom);
            float correction = change - _bend;
            return Quaternion.AngleAxis(angle - _side * correction, Vector3.forward);
        }

        private float FindHeading(Vector3 target, Vector3 radial, Vector3 hint, float reach)
        {
            float side = Mathf.InverseLerp(.034f, .156f, radial.x * _side);
            float span = Mathf.Lerp(101, 138, side);
            Vector3 previous = Bearing(_direction);
            float grip = Mathf.Lerp(.009f, .163f, _alignment);
            float score = float.MaxValue;
            float choice = _direction;
            const int Steps = 24;
            for (int i = -Steps; i <= Steps; i++)
            {
                float heading = (float)i / Steps * span;
                Vector3 unit = Bearing(heading);
                float extent = GetExtent(target, radial, unit, reach);
                Vector3 limb = radial - unit * extent;
                float high = Mathf.Max(0, limb.y + .059f);
                float outside = Mathf.Max(0, limb.x * _side - .107f);
                float inward = Mathf.Max(0, -limb.x * _side - .067f);
                float excess = Mathf.Max(0, limb.magnitude - .158f);
                float twist = Mathf.Max(0, unit.x * _side - .173f);
                float cost = (target - unit * extent).sqrMagnitude;
                cost += grip * (1 - Vector3.Dot(unit, hint)) + .0053f * (1 - Vector3.Dot(unit, previous));
                cost += 31 * excess * excess + 6.72f * high * high;
                cost += 2.74f * outside * outside + 1.91f * inward * inward;
                cost += twist * twist * .032f;
                if (score > cost)
                {
                    score = cost;
                    choice = heading;
                }
            }

            return choice;
        }

        private float GetExtent(Vector3 target, Vector3 radial, Vector3 unit, float reach)
        {
            float natural = Vector3.Dot(target, unit);
            float along = Vector3.Dot(radial, unit);
            return Mathf.Clamp(Mathf.Max(natural, along - .17f), reach + .043f, reach + .219f);
        }

        private Vector3 Bearing(float angle)
        {
            float phase = angle * Mathf.Deg2Rad;
            return new Vector3(-_side * Mathf.Cos(phase), Mathf.Sin(phase), 0);
        }

        private Vector3 Solve(Vector3 shoulder, Vector3 seam, Vector3 target, float open)
        {
            float upper = Humerus * _size;
            float lower = Radius * _size;
            Vector3 run = target - shoulder;
            float reach = Mathf.Max(.001f, run.magnitude);
            Vector3 axis = run / reach;
            float along = (upper * upper - lower * lower + reach * reach) / (2 * reach);
            along = Mathf.Clamp(along, .014f, upper);
            float radius = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector3 pole = new Vector3(_side * (.55f + open * .59f), -1.17f, .37f);
            Vector3 offset = Vector3.ProjectOnPlane(pole, axis);
            if (offset.sqrMagnitude < .0001f)
            {
                offset = Vector3.right * _side;
            }

            Vector3 hinge = shoulder + axis * along + offset.normalized * radius;
            Vector3 start = Project(seam, 0);
            Vector3 end = Project(target, 0);
            Vector3 joint = Project(hinge, 0);
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.253f, .156f, end.y));
            float side = Mathf.Clamp(_side * (joint.x - start.x), -.043f, .061f + .038f * open);
            float drop = Mathf.Clamp(start.y - joint.y, .047f, .141f);
            joint.x = start.x + _side * Mathf.Lerp(.024f, side, rise);
            joint.y = start.y - Mathf.Lerp(.107f, drop, rise);
            return Project(joint, hinge.z);
        }

        private Vector3 Project(Vector3 point, float depth)
        {
            Vector3 delta = _eye - point;
            if (delta.z > -.047f)
            {
                return point;
            }

            return point + delta * ((depth - point.z) / delta.z);
        }

        private void Link(SpriteRenderer layer, Vector3 start, Vector3 end, Sprite piece, float length)
        {
            Vector3 axis = end - start;
            float distance = axis.magnitude * 500 / _size;
            if (distance < 6.5f)
            {
                float span = _size * Compensate(start.z);
                Draw(layer, _page.Bend, (start + end) * .5f, Quaternion.identity, span, span);
                return;
            }

            if (piece == _page.Lower && distance < 37)
            {
                piece = _page.Short;
                length = 29;
            }

            float turn = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
            Quaternion tilt = Quaternion.AngleAxis(turn, Vector3.forward);
            float swell = Mathf.Lerp(.999f, 1.074f, Mathf.InverseLerp(51, 10, distance));
            float width = _size * swell * Compensate(start.z);
            float overlap = 3.13f;
            if (piece == _page.Upper)
            {
                width = _size * 1.011f;
                overlap = 5.86f;
            }

            Draw(layer, piece, start, tilt, _size * (distance + overlap) / length, width);
        }

        private void Draw(SpriteRenderer layer, Sprite drawing, Vector3 position, Quaternion spin, float x, float y)
        {
            if (layer.sprite != drawing)
            {
                layer.sprite = drawing;
            }

            layer.color = _source.color;
            layer.transform.SetLocalPositionAndRotation(position, spin);
            layer.transform.localScale = new Vector3(x, y, 1);
        }
    }
}
