using UnityEngine;

namespace Landing.World
{
    public partial class ShelfGrip
    {
        private readonly ShelfPattern[] _views = new[]
        {
            new ShelfPattern("Turn30", new Vector2(45, 149), new Vector2(42, 188), new Vector2(32, 289)),
            new ShelfPattern("Turn60", new Vector2(53, 149), new Vector2(50, 189), new Vector2(48, 289)),
            new ShelfPattern("Side", new Vector2(60, 149), new Vector2(58, 187), new Vector2(56, 284)),
            new ShelfPattern("Turn120", new Vector2(95, 149), new Vector2(97, 190), new Vector2(115, 289)),
            new ShelfPattern("Turn150", new Vector2(99, 149), new Vector2(102, 189), new Vector2(121, 287))
        };

        private readonly ShelfPattern[] _farViews =
        {
            new ShelfPattern("Turn30", new Vector2(108, 150), new Vector2(108, 188), new Vector2(138, 287)),
            new ShelfPattern("Turn60", new Vector2(87, 150), new Vector2(87, 188), new Vector2(117, 287)),
            new ShelfPattern("Side", new Vector2(69, 150), new Vector2(69, 188), new Vector2(61, 286)),
            new ShelfPattern("Turn120", new Vector2(44, 151), new Vector2(44, 189), new Vector2(17, 288)),
            new ShelfPattern("Turn150", new Vector2(36, 152), new Vector2(36, 190), new Vector2(11, 288))
        };

        public bool IsFar { get; private set; }
        public ShelfPattern View { get; private set; }
        public bool IsProfile => View.Drawing != null;
        public float Rotation { get; private set; }
        public Vector3 Hinge { get; private set; }
        public Vector3 Seam { get; private set; }
        public Vector3 Shoulder { get; private set; }
        public float ElbowDepth { get; private set; }

        public void SetView(float depth, bool isFlipped)
        {
            float angle = Mathf.Acos(Mathf.Clamp(depth, -1, 1)) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(angle / 30) - 1;
            View = default;
            IsFar = false;
            if (index >= 0 && index < _views.Length)
            {
                View = _views[index];
                IsFar = isFlipped;
                if (IsFar)
                {
                    View = _farViews[index];
                }
            }
        }

        public Vector3 ReachAcross(Transform stage, Vector3 contact, Vector3 observer, float phase,
            float radius, PaperActor ink)
        {
            float sign = 1;
            if (ink.Surface.flipX)
            {
                sign = -1;
            }

            float grab = Ramp(phase, 0, .479f);
            float close = Ramp(phase, .425f, .522f);
            float store = Ramp(phase, .577f, .976f);
            float reach = grab * (1 - store);
            float swing = Mathf.Sin(Mathf.PI * grab);
            float unit = ink.Pivot.lossyScale.y / 500;
            Shoulder = Locate(stage, ink, View.Shoulder);
            Vector3 start = Locate(stage, ink, View.Fingers);
            Vector3 target = stage.InverseTransformPoint(contact);
            Vector3 grip = Vector3.Lerp(start, target, grab);
            grip += new Vector3(sign * .055f, .036f, -.043f) * swing;
            Fold(stage.InverseTransformPoint(observer), grip, unit, reach, sign);
            var open = new WristPose(GripDrawing.Rest, start, -84, radius);
            var ready = new WristPose(GripDrawing.Cradle, grip, 31, radius);
            var take = new WristPose(GripDrawing.Fist, grip, 22, radius);
            WristPose pose = open.MoveTo(ready.MoveTo(take, close), Ramp(phase, 0, .223f));
            var hand = new WristPose(pose.Drawing, grip, pose.Angle, radius);
            _reach = 0;
            _support = 0;
            if (ink.Surface.flipX)
            {
                Left = hand;
                _support = 1;
            }
            else
            {
                Right = hand;
                _reach = 1;
            }

            _lift = 0;
            _wrap = .43f;
            if (IsFar)
            {
                _wrap = 0;
            }

            return stage.TransformPoint(grip);
        }

        private Vector3 Locate(Transform stage, PaperActor ink, Vector2 pin)
        {
            float unit = ink.Surface.sprite.rect.height / 500;
            Vector3 point = ink.GetPaintPoint(pin.x * unit, pin.y * unit, 0, true);
            return stage.InverseTransformPoint(point);
        }

        private void Fold(Vector3 eye, Vector3 palm, float unit, float reach, float sign)
        {
            Vector3 ray = palm - eye;
            Vector3 projected = eye - ray * (eye.z / Mathf.Max(.06f, ray.z));
            Vector3 offset = (projected - Shoulder) / unit;
            var target = new Vector2(sign * offset.x, offset.y);
            float span = Mathf.Max(.08f, target.magnitude);
            Vector2 axis = target / span;
            float upper = Mathf.Clamp(34 + .302f * span, 65, 87);
            float forearm = Mathf.Clamp(47 + .263f * span, 66, 94);
            float along = (span * span + upper * upper - forearm * forearm) / (2 * span);
            float depth = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector2 elbow = axis * along - Vector2.Perpendicular(axis) * depth;
            float turn = Mathf.Atan2(elbow.x, -elbow.y);
            Vector2 rest = View.Cuff - View.Shoulder;
            float home = Mathf.Atan2(rest.x, rest.y);
            float lift = Ramp(reach, .032f, .469f);
            float raised = 1.968f;
            if (View.Drawing == "Turn150" || View.Drawing == "Turn120")
            {
                if (turn < -1.571f)
                {
                    turn += 2 * Mathf.PI;
                }

                raised += .677f * Ramp(target.y, 3, 73);
            }

            turn = Mathf.Lerp(home, Mathf.Clamp(turn, -.467f, raised), lift);
            Rotation = turn - home;
            Vector3 line = new Vector3(sign * Mathf.Sin(turn), -Mathf.Cos(turn), 0);
            Hinge = Shoulder + line * (unit * upper);
            Seam = Shoulder + line * (unit * rest.magnitude);
            ElbowDepth = palm.z * .514f;
        }
    }
}
