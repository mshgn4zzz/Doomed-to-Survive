using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class PairCooking : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _eye;
        private readonly Transform _glove;
        private readonly Transform _pinch;
        private readonly Transform _left;
        private readonly Transform _right;
        private readonly Transform _bottle;
        private readonly Transform _raw;
        private readonly Transform _spoon;
        private readonly Transform _filter;
        private readonly Transform _pour;
        private readonly Transform _trickle;
        private float _phase;
        private bool _isFiltering;

        public PairCooking(PropLibrary props, Transform rig, Transform eye, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • supper").transform;
            _frame.SetParent(rig, false);
            _eye = eye;
            First = new Serving(props, _frame, right, 1);
            Second = new Serving(props, _frame, left, -1);
            _glove = props.Add("Cradle", _frame, FieldRig.PartnerLayer);
            _pinch = props.Add("ThreadGrip", _frame, FieldRig.PartnerLayer);
            _left = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            _right = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            _bottle = props.Add("WaterBottle", _frame, FieldRig.PartnerLayer);
            _raw = props.Add("PipeWater", _frame, FieldRig.PartnerLayer);
            _spoon = props.Add("DiningSpoon", _frame, FieldRig.PartnerLayer);
            _filter = props.Add("DrinkingFilter", _frame, FieldRig.PartnerLayer);
            _pour = props.Add("PourStream", _frame, FieldRig.PartnerLayer);
            _trickle = props.Add("PourStream", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsFiltering => _filter.gameObject.activeInHierarchy;
        public bool IsPouring => _pour.gameObject.activeInHierarchy;
        public bool IsStirring => _spoon.gameObject.activeInHierarchy;
        public Serving First { get; }
        public Serving Second { get; }
        public Vector3 Stream => _pour.position;
        public Vector3 Lip { get; private set; }
        public Vector3 Bowl { get; private set; }

        public void Show(SharedMeal meal, Vector3 chest)
        {
            _phase = meal.Phase;
            _frame.gameObject.SetActive(true);
            _isFiltering = meal.Plan.Result == Item.Water;
            float lift = Ramp(.045f, .243f) * (1 - Ramp(.832f, .995f));
            float swap = Ramp(.394f, .528f);
            float height = Mathf.Clamp(_eye.position.y - _frame.position.y - 1.59f, -.65f, .145f);
            float drop = Mathf.Max(0, -height * .233f);
            if (_isFiltering)
            {
                drop += .049f;
            }
            var result = meal.Plan.Result;
            float baseFill = .264f;
            if (_isFiltering)
            {
                baseFill = 0;
            }

            float first = Mathf.Lerp(baseFill, 1, Ramp(.256f, .422f));
            float second = Mathf.Lerp(baseFill, 1, Ramp(.53f, .719f));
            First.Hold(chest, result, lift, first, 1 - swap, drop);
            Second.Hold(chest, result, lift, second, swap, drop);

            float active = Ramp(.141f, .25f) * (1 - Ramp(.737f, .847f));
            bool isClose = (_frame.position - _eye.position).sqrMagnitude < 5.84f;
            bool isShowing = isClose && _phase > .074f && _phase < .917f;
            _glove.gameObject.SetActive(isShowing);
            _pinch.gameObject.SetActive(isShowing);
            _left.gameObject.SetActive(isShowing);
            _right.gameObject.SetActive(isShowing);
            _spoon.gameObject.SetActive(isShowing && _isFiltering == false);
            _filter.gameObject.SetActive(isShowing && _isFiltering);
            _bottle.gameObject.SetActive(isShowing && _isFiltering == false);
            _raw.gameObject.SetActive(isShowing && _isFiltering);
            if (isShowing == false)
            {
                _pour.gameObject.SetActive(false);
                _trickle.gameObject.SetActive(false);
                return;
            }

            Vector3 centre = Vector3.Lerp(First.Cup.localPosition, Second.Cup.localPosition, swap);
            float crossover = Mathf.Sin(Mathf.PI * swap);
            float stream = Ramp(.223f, .257f) * (1 - Ramp(.388f, .416f));
            stream += Ramp(.506f, .537f) * (1 - Ramp(.699f, .728f));
            float level = Mathf.Lerp(first, second, swap);
            Vector3 spot = centre + new Vector3(.009f, -.04f + .075f * level, .008f);
            if (_isFiltering)
            {
                spot = Filter(centre, spot, active, crossover);
            }
            else
            {
                _trickle.gameObject.SetActive(false);
                Stir(centre, active, crossover);
            }

            Pour(spot, active, crossover, stream);
        }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
        }

        private Vector3 Filter(Vector3 centre, Vector3 spot, float active, float cross)
        {
            Vector3 ready = centre + new Vector3(.004f, .114f + cross * .031f, .004f);
            Vector3 rest = LocalElbow(-1) + new Vector3(.019f, -.127f, -.186f);
            Vector3 funnel = Vector3.Lerp(rest, ready, active);
            _filter.SetLocalPositionAndRotation(funnel, Quaternion.Euler(-4, 17, -3));
            Vector3 handle = _filter.TransformPoint(-.111f, .026f, .001f);
            Pinch(handle, Quaternion.Euler(-22, 151, -18));
            Vector3 drip = _frame.InverseTransformPoint(_filter.TransformPoint(0, -.047f, 0));
            float width = Ramp(.259f, .295f) * (1 - Ramp(.387f, .423f));
            width += Ramp(.539f, .58f) * (1 - Ramp(.708f, .773f));
            Flow(_trickle, drip, spot, width * .64f);
            return funnel + new Vector3(.003f, .024f, .008f);
        }

        private void Pour(Vector3 spot, float active, float cross, float stream)
        {
            Vector3 placement = spot + new Vector3(.012f, .091f + .029f * cross, .007f);
            float tilt = 95 * active + 15 * stream - cross * 28;
            var axis = new Vector3(.389f, 0, -.921f);
            Quaternion spin = Quaternion.AngleAxis(-tilt, axis) * Quaternion.Euler(0, 167, 0);
            Vector3 top = new Vector3(0, .13f, -.003f);
            Vector3 rest = LocalElbow(1) + new Vector3(-.053f, -.083f, -.243f);
            Vector3 at = Vector3.Lerp(rest, placement - spin * top, active);
            Transform supply = _bottle;
            if (_isFiltering)
            {
                supply = _raw;
            }

            supply.SetLocalPositionAndRotation(at, spin);
            Lip = supply.TransformPoint(top);
            Flow(_pour, _frame.InverseTransformPoint(Lip), spot, stream);
            Quaternion hold = Quaternion.AngleAxis(-tilt * .419f, axis) * Quaternion.Euler(0, 171, -8);
            _glove.localScale = Vector3.one * .871f;
            _glove.SetLocalPositionAndRotation(at + new Vector3(.006f, -.008f, .011f), hold);
            Bind(_left, _glove.TransformPoint(-.097f, -.037f, -.059f), 1);
        }

        private void Stir(Vector3 centre, float active, float cross)
        {
            float angle = _phase * 55;
            var pocket = new Vector3(-.014f + .011f * Mathf.Cos(angle), .014f, .003f + .009f * Mathf.Sin(angle));
            pocket.y += .089f * cross;
            Vector3 rest = LocalElbow(-1) + new Vector3(.014f, -.167f, -.168f);
            Vector3 bowl = Vector3.Lerp(rest, centre + pocket, active);
            Bowl = _frame.TransformPoint(bowl);
            Quaternion turn = Quaternion.Euler(57 * active, 136 + 5.7f * Mathf.Cos(angle), -11);
            _spoon.SetLocalPositionAndRotation(bowl - turn * Vector3.forward * .105f, turn);
            Pinch(_spoon.TransformPoint(0, .003f, -.027f), Quaternion.Euler(-21, 136, -15));
        }

        private void Pinch(Vector3 hand, Quaternion spin)
        {
            _pinch.SetPositionAndRotation(hand, _frame.rotation * spin);
            _pinch.localScale = Vector3.one * .915f;
            Bind(_right, _pinch.TransformPoint(.096f, -.031f, -.075f), -1);
        }

        private void Flow(Transform liquid, Vector3 start, Vector3 end, float amount)
        {
            liquid.gameObject.SetActive(amount > .04f);
            if (amount <= .04f)
            {
                return;
            }

            Vector3 run = end - start;
            liquid.SetLocalPositionAndRotation(start, Quaternion.FromToRotation(Vector3.up, run));
            liquid.localScale = new Vector3(amount, run.magnitude, amount);
        }

        private void Bind(Transform sleeve, Vector3 hand, int side)
        {
            Vector3 reach = hand - _frame.TransformPoint(LocalElbow(side));
            sleeve.SetPositionAndRotation(hand, Quaternion.LookRotation(reach));
            sleeve.localScale = new Vector3(.84f, .84f, reach.magnitude / .48f);
        }

        private Vector3 LocalElbow(int side)
        {
            return _frame.InverseTransformPoint(_eye.position) + new Vector3(.268f * side, -.393f, .042f);
        }

        private float Ramp(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, _phase));
        }
    }
}
