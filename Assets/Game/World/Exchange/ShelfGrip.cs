using UnityEngine;

namespace Landing.World
{
    public class ShelfGrip : InkGesture
    {
        private float _lift;
        private float _reach;
        private float _wrap;
        private float _support;

        public override float SleeveLift => _lift;
        public override float Reach => _reach;
        public override float Support => _support;

        public override float GetWrap(float side)
        {
            return _wrap;
        }

        public Vector3 Take(Transform stage, Vector3 contact, float phase, bool isBack, float radius)
        {
            float open = Ramp(phase, 0, .391f);
            float close = Ramp(phase, .433f, .52f);
            float returnToBelt = Ramp(phase, .61f, .978f);
            float active = open * (1 - returnToBelt);
            _wrap = Ramp(phase, .474f, .682f);
            float direction = -1;
            if (isBack)
            {
                direction = 1;
            }

            Vector3 point = stage.InverseTransformPoint(contact);
            float angle = Mathf.Lerp(-9, 86, Mathf.InverseLerp(-.253f, .381f, point.y));
            var rest = new WristPose(GripDrawing.Rest, new Vector3(.209f * direction, -.302f, 0), -87, .016f);
            var grasp = new WristPose(GripDrawing.Cradle, point, angle, radius);
            var pinch = new WristPose(GripDrawing.Fist, point, angle - 7, radius);
            var side = new WristPose(GripDrawing.Fist, new Vector3(.227f * direction, -.249f, .006f), -72, radius);
            WristPose hand = rest.MoveTo(grasp.MoveTo(pinch, close), open);
            hand = hand.MoveTo(side, returnToBelt);
            float arc = Mathf.Sin(Mathf.PI * active);
            Vector3 bend = new Vector3(.051f * arc * direction, .017f * arc, .083f * arc * direction);
            hand = new WristPose(hand.Drawing, hand.Contact + bend, hand.Angle, hand.Radius);
            _reach = 0;
            _support = 0;
            if (isBack)
            {
                Left = hand;
                _support = open;
            }
            else
            {
                Right = hand;
                _reach = open;
            }

            _lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.194f, .458f, hand.Contact.y));
            Spread = .18f * active;
            FollowTools(hand.Contact, phase, active, active);
            return stage.TransformPoint(hand.Contact);
        }
    }
}
