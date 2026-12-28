using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaCraft : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _leftHand;
        private readonly Transform _rightHand;
        private readonly Transform _pinch;
        private readonly MilaArm _right;
        private readonly MilaArm _left;
        private readonly Transform _raw;
        private readonly Transform _filter;
        private readonly Transform _bottle;
        private readonly Transform _pour;
        private readonly Transform _gauze;
        private readonly Transform _ribbon;
        private Vector3 _chest;
        private float _phase;

        public MilaCraft(PropLibrary props, Transform frame, MilaArm right, MilaArm left)
        {
            _right = right;
            _left = left;
            _frame = new GameObject("Mila • field repairs").transform;
            _frame.SetParent(frame, false);
            _leftHand = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            _rightHand = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            _pinch = props.Add("MilaPinch", _frame, FieldRig.PartnerLayer);
            _raw = props.Add("PipeWater", _frame, FieldRig.PartnerLayer);
            _bottle = props.Add("WaterBottle", _frame, FieldRig.PartnerLayer);
            _pour = props.Add("PourStream", _frame, FieldRig.PartnerLayer);
            _filter = props.Add("DrinkingFilter", _frame, FieldRig.PartnerLayer);
            _gauze = props.Add("BandageRoll", _frame, FieldRig.PartnerLayer);
            _ribbon = props.Add("LooseBandage", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsPouring => _pour.gameObject.activeInHierarchy;
        public bool IsRolling => _ribbon.gameObject.activeInHierarchy;
        public Vector3 Outlet => _pour.position;
        public Vector3 Mouth => _raw.TransformPoint(0, .132f, 0);
        public Vector3 End => _pour.TransformPoint(0, 1, 0);
        public Vector3 Funnel => _filter.TransformPoint(0, .025f, 0);

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
        }

        public void Show(FieldCraft craft, Vector3 chest)
        {
            _chest = chest;
            _phase = craft.Phase;
            _frame.gameObject.SetActive(true);
            bool isPouring = craft.Plan.Result == Item.Water;
            _raw.gameObject.SetActive(isPouring);
            _bottle.gameObject.SetActive(isPouring);
            _filter.gameObject.SetActive(craft.Plan.Result != Item.Bandage);
            _gauze.gameObject.SetActive(craft.Plan.Result == Item.Bandage);
            _ribbon.gameObject.SetActive(isPouring == false && _phase < .724f);
            _rightHand.gameObject.SetActive(isPouring);
            _pinch.gameObject.SetActive(isPouring == false);

            float lift = Ramp(.022f, .204f) * (1 - Ramp(.843f, .993f));
            var ready = new Vector3(-.064f, -.241f, .29f);
            Vector3 at = chest + Vector3.Lerp(new Vector3(-.144f, -.414f, .112f), ready, lift);
            at.y += .005f * Mathf.Cos(_phase * 16);
            if (isPouring)
            {
                Pour(at, lift);
            }
            else
            {
                _pour.gameObject.SetActive(false);
                Line(at, lift, craft.Plan.Result == Item.Filter);
            }
        }

        private void Pour(Vector3 at, float lift)
        {
            at.y -= .044f;
            float aim = Ramp(.14f, .383f) * (1 - Ramp(.737f, .897f));
            float wet = Ramp(.313f, .381f) * (1 - Ramp(.687f, .748f));
            _bottle.SetLocalPositionAndRotation(at, Quaternion.Euler(0, 10, 0));
            Vector3 neck = at + new Vector3(0, .153f, 0);
            _filter.SetLocalPositionAndRotation(neck, Quaternion.Euler(0, 15, 0));
            HoldLeft(at, Quaternion.Euler(0, 7, -13), .954f);

            var start = new Vector3(.173f, -.35f, .168f);
            Vector3 prepare = _chest + Vector3.Lerp(start, new Vector3(.163f, -.138f, .259f), lift);
            Quaternion spin = Quaternion.Euler(5, 0, 7 + 108 * aim + 3.2f * Mathf.Sin(_phase * 27) * wet);
            Vector3 stop = neck + new Vector3(.007f, .121f, 0);
            Vector3 grip = Vector3.Lerp(prepare, stop - spin * new Vector3(0, .132f, 0), aim);
            _raw.SetLocalPositionAndRotation(grip, spin);
            _rightHand.SetLocalPositionAndRotation(grip, Quaternion.Euler(2, -15, 5 + 44 * aim));
            Vector3 wrist = _rightHand.TransformPoint(.055f, -.024f, -.067f);
            _right.ReachFor(_chest + Vector3.right * .127f, wrist, -.114f, aim * .042f);

            _pour.gameObject.SetActive(wet > .008f);
            Vector3 stream = Funnel - Mouth;
            if (wet > .008f)
            {
                _pour.SetPositionAndRotation(Mouth, Quaternion.FromToRotation(Vector3.up, stream));
                _pour.localScale = new Vector3(.816f * wet, stream.magnitude, .816f * wet);
            }
        }

        private void Line(Vector3 at, float lift, bool isFilter)
        {
            float pull = Ramp(.139f, .334f) * (1 - Ramp(.341f, .724f));
            float stow = Ramp(.754f, .923f);
            float roll = _phase * 33.6f;
            float twist = Mathf.Sin(roll);
            float squeeze = Ramp(.452f, .697f);
            float press = squeeze * (1 - stow);
            at.x -= .091f * pull;
            at.y += lift * .112f + .024f * twist * pull;
            float radius = .61f + .36f * squeeze;
            var holding = Quaternion.Euler(-6, 14, -8 + 14 * twist * pull);
            Vector3 rim = at + new Vector3(.026f, .038f, .006f);
            if (isFilter)
            {
                _filter.SetLocalPositionAndRotation(at, Quaternion.Euler(0, 13, -7));
                rim.y -= .037f * press;
                HoldLeft(at - Vector3.up * .016f, holding, .895f);
            }
            else
            {
                at += Vector3.forward * .026f;
                _gauze.SetLocalPositionAndRotation(at, Quaternion.Euler(0, 0, 90 + 8 * twist) *
                    Quaternion.Euler(roll * Mathf.Rad2Deg, 0, 0));
                _gauze.localScale = new Vector3(1, radius, radius);
                rim = at + new Vector3(.013f, .003f, .028f * radius);
                HoldLeft(at, holding, .843f);
            }

            Vector3 tip = rim + new Vector3(.046f + .252f * pull + .126f * stow, .064f * pull, .025f);
            tip.y -= (1 - lift) * .014f + .103f * stow;
            tip.z += .042f * pull - .096f * stow;
            Vector3 ribbon = tip - rim;
            Quaternion angle = Quaternion.LookRotation(ribbon, Vector3.forward);
            _ribbon.SetLocalPositionAndRotation(rim, angle);
            _ribbon.localScale = new Vector3(.908f, 1, ribbon.magnitude);
            _pinch.SetLocalPositionAndRotation(tip, Quaternion.Euler(10, -5, 17 + 9 * twist * pull));
            Vector3 wrist = _pinch.TransformPoint(.092f, -.032f, -.066f);
            _right.ReachFor(_chest + Vector3.right * .127f, wrist, -.195f);
        }

        private void HoldLeft(Vector3 centre, Quaternion angle, float size)
        {
            _leftHand.localScale = new Vector3(-size, size, size);
            _leftHand.SetLocalPositionAndRotation(centre, angle);
            Vector3 wrist = _leftHand.TransformPoint(.055f, -.024f, -.067f);
            _left.ReachFor(_chest - Vector3.right * .127f, wrist, -.161f);
        }

        private float Ramp(float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, _phase));
        }
    }
}
