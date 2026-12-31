using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaCraft
    {
        private readonly Transform _roll;
        private readonly Transform _wrap;
        private bool _isRolled;

        public bool IsBinding { get; private set; }

        public bool CanBind(ItemUse use)
        {
            return _isRolled && IsVisible && use.Item == Item.Bandage && use.IsAutomatic;
        }

        public void Bind(ItemUse use, Transform stage)
        {
            IsBinding = true;
            _phase = use.Phase;
            _frame.SetPositionAndRotation(stage.position, stage.rotation);
            float higher = Step(.027f, .233f);
            float relax = Step(.811f, .994f);
            float reach = higher * (1 - relax);
            float tight = Step(.607f, .665f) * (1 - Step(.695f, .761f));
            float turn = Step(.277f, .683f);
            var grip = new Vector3(-.052f + .018f * turn, .093f - .016f * tight, -.244f);
            var extend = new WristPose(GripDrawing.Loose, grip, 32 - 24 * turn, .027f);
            Left = GetFreeHand().MoveTo(extend, higher).MoveTo(GetRest(1), relax);
            Spread = .134f + .107f * reach;
            FollowTools(grip + Vector3.right * .073f, _phase, .98f, reach + .36f * tight);
            Feeling = Mood.Worried;
            if (use.IsApplied)
            {
                Feeling = Mood.Relieved;
            }

            IsBlinking = tight > .615f;
        }

        public void WindAround(Vector3 wrist, Vector3 elbow)
        {
            Vector3 forearm = wrist - elbow;
            Vector3 axis = forearm.normalized;
            Quaternion seat = Quaternion.LookRotation(axis, Vector3.back);
            Vector3 across = seat * Vector3.right;
            float turn = Step(.277f, .683f);
            float tighten = Step(.522f, .719f);
            float touch = Step(.055f, .266f);
            float angle = -.812f + turn * Mathf.PI * 2;
            Vector3 radius = Mathf.Cos(angle) * Vector3.back + Mathf.Sin(angle) * across;
            float width = Mathf.Min(.077f, forearm.magnitude * .635f);
            float fromHand = Mathf.Min(.013f, forearm.magnitude * .076f);
            Vector3 seam = wrist - axis * fromHand;
            Vector3 site = seam - axis * (width * (.219f + .63f * turn));
            _wrap.gameObject.SetActive(_phase >= .267f);
            _wrap.SetLocalPositionAndRotation(seam, seat);
            _wrap.localScale = new Vector3(.427f, .427f, width / .076f * (.47f + .53f * turn));

            Vector3 around = site + radius * (.091f - .035f * tighten);
            Vector3 point = Vector3.Lerp(GetReadyPosition(), around, touch);
            Quaternion spin = seat * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(381 * turn, 0, 0);
            _roll.SetLocalPositionAndRotation(point, Quaternion.Slerp(GetReadyRotation(), spin, touch));
            float size = 1 - .862f * tighten;
            _roll.localScale = new Vector3(1, size, size);
            _roll.gameObject.SetActive(_phase < .724f);
            bool isBand = _phase >= .237f && _phase < .714f;
            _gauze.gameObject.SetActive(isBand);
            if (isBand)
            {
                Vector3 edge = site + radius * .031f;
                Vector3 strip = point - radius * (.032f * size) - edge;
                _gauze.SetLocalPositionAndRotation(edge,
                    Quaternion.LookRotation(strip, axis) * Quaternion.Euler(0, 0, 90));
                _gauze.localScale = new Vector3(.942f, 1, strip.magnitude);
            }

            WristPose hold = HoldRoll(point, 29 + 16 * turn, size);
            var press = new WristPose(GripDrawing.Brush, site + new Vector3(-.007f, .008f, -.035f), 18, .008f);
            WristPose release = hold.MoveTo(press, Step(.691f, .787f));
            Right = release.MoveTo(GetRest(-1), Step(.816f, .993f));
        }

        private void RollCloth()
        {
            float lift = Step(.049f, .234f);
            float stretch = Step(.145f, .327f);
            float tight = Step(.322f, .762f);
            float finish = Step(.735f, .914f);
            float loose = 1 - finish;
            float twist = Mathf.Sin(15 * tight) * Mathf.Sin(Mathf.PI * tight);
            float width = .062f + .159f * stretch - .163f * tight;
            float level = -.11f + .124f * lift - .043f * tight;
            var centre = new Vector3(-width * .514f, level - .016f * twist, -.212f - .013f * lift);
            float draw = Step(.012f, .17f);
            var belt = new Vector3(-.175f, -.271f, -.045f);
            centre = Vector3.Lerp(belt, centre, draw);
            centre = Vector3.Lerp(centre, GetReadyPosition(), finish);
            var span = new Vector3(width, -.077f + .071f * tight + .022f * twist, -.021f + .052f * stretch);
            span.y *= stretch;
            span.z *= stretch;
            Vector3 normal = Vector3.ProjectOnPlane(Vector3.back, span).normalized;
            Vector3 edge = Vector3.Lerp(centre + span, GetFreeHand().Contact, finish);
            float thickness = Mathf.Sqrt(Mathf.Lerp(.073f, 1, tight));
            Vector3 root = centre + normal * (.033f * thickness);
            Vector3 strip = edge - root;
            Quaternion front = Quaternion.LookRotation(span, normal);
            Quaternion turn = Quaternion.Slerp(Quaternion.Euler(24, 21, -19), front, draw) *
                Quaternion.Euler(577 * tight, 0, 0);
            _roll.SetLocalPositionAndRotation(centre, Quaternion.Slerp(turn, GetReadyRotation(), finish));
            _roll.localScale = new Vector3(1, thickness, thickness);
            _gauze.gameObject.SetActive(_phase >= .164f && _phase < .764f);
            _gauze.SetLocalPositionAndRotation(root, Quaternion.LookRotation(strip, normal));
            _gauze.localScale = new Vector3(1.029f, 1, strip.magnitude);

            float grab = Mathf.Lerp(-73, 29 + loose * (5 + 13 * twist), draw);
            Right = HoldRoll(centre, grab, thickness);
            var pinch = new WristPose(GripDrawing.Pinch, edge, 32 - 19 * tight, .011f);
            Left = GetRest(1).MoveTo(pinch, Step(.028f, .164f)).MoveTo(GetFreeHand(), finish);
            Spread = .134f + .162f * loose;
            FollowTools(centre, _phase, .96f, lift + .202f * twist);
        }

        private WristPose HoldRoll(Vector3 point, float angle, float size)
        {
            Vector3 grip = point + new Vector3(-.009f, -.011f, -.002f);
            return new WristPose(GripDrawing.Cradle, grip, angle, .034f * size);
        }

        private Vector3 GetReadyPosition()
        {
            return new Vector3(-.081f, .022f, -.226f);
        }

        private Quaternion GetReadyRotation()
        {
            return Quaternion.Euler(-28, -6, 79);
        }

        private WristPose GetFreeHand()
        {
            return new WristPose(GripDrawing.Loose, new Vector3(.076f, -.018f, -.171f), 21, .023f);
        }
    }
}
