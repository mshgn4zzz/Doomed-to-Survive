using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaCraft : InkGesture, IHandAction
    {
        private const float FilterHeight = .153f;
        private readonly Transform _frame;
        private readonly Transform _raw;
        private readonly Transform _filter;
        private readonly Transform _bottle;
        private readonly Transform _pour;
        private readonly Transform _gauze;
        private float _phase;
        private float _rightTuck;
        private float _leftTuck;
        private bool _isReadyToDrink;

        public MilaCraft(PropLibrary props, Transform frame)
        {
            _frame = new GameObject("Mila • field repairs").transform;
            _frame.SetParent(frame, false);
            _raw = props.AddHeld("PipeWater", _frame);
            _bottle = props.AddHeld("WaterBottle", _frame);
            _filter = props.AddHeld("DrinkingFilter", _frame);
            _gauze = props.AddHeld("LooseBandage", _frame);
            _roll = props.AddHeld("BandageRoll", _frame);
            _wrap = props.AddHeld("Wrap", _frame);
            _pour = props.Add("PourStream", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsPouring => _pour.gameObject.activeInHierarchy;
        public float Seconds { get; private set; }
        public Vector3 Outlet => _pour.position;
        public Vector3 Grip => _raw.TransformPoint(0, -.044f, 0);
        public Vector3 Mouth => _raw.TransformPoint(0, .132f, 0);
        public Vector3 End => _pour.TransformPoint(0, 1, 0);
        public Vector3 Funnel => _filter.TransformPoint(0, .025f, 0);

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            _isReadyToDrink = false;
            _isRolled = false;
            IsBinding = false;
        }

        public void Show(FieldCraft craft, Transform stage)
        {
            _phase = craft.Phase;
            Seconds = craft.Elapsed;
            _rightTuck = 0;
            _leftTuck = 0;
            bool isWater = craft.Plan.Result == Item.Water;
            bool isFilter = craft.Plan.Result == Item.Filter;
            bool isCloth = craft.Plan.Result == Item.Bandage;
            IsBinding = false;
            _isRolled = isCloth && craft.IsMade;
            _wrap.gameObject.SetActive(false);
            _roll.gameObject.SetActive(isCloth);
            _isReadyToDrink = isWater && _phase >= .76f;
            _frame.gameObject.SetActive(true);
            _bottle.gameObject.SetActive(isWater || isFilter);
            _raw.gameObject.SetActive(isWater);
            _filter.gameObject.SetActive(isWater || isFilter);
            _gauze.gameObject.SetActive(isCloth || isFilter && _phase < .719f);
            _pour.gameObject.SetActive(false);
            _frame.SetPositionAndRotation(stage.position, stage.rotation);
            if (isCloth)
            {
                RollCloth();
                return;
            }

            float lift = Step(.014f, .241f) * (1 - Step(.844f, .998f));
            if (isWater)
            {
                Pour(lift);
            }
            else
            {
                FitCloth(lift);
            }
        }

        public override float GetArmRoom(float side)
        {
            float tuck = GetTuck(side);
            return .74f * Ramp(tuck, 0, .223f) * (1 - Ramp(tuck, .367f, .667f));
        }

        public override float GetWrap(float side)
        {
            if (side < 0 && _raw.gameObject.activeSelf)
            {
                return Ramp(_raw.localPosition.z, -.096f, .049f);
            }

            return Ramp(GetTuck(side), .043f, .238f);
        }

        private float GetTuck(float side)
        {
            if (side > 0)
            {
                return _leftTuck;
            }

            return _rightTuck;
        }

        private float Step(float start, float end)
        {
            return Ramp(_phase, start, end);
        }

        private void FitCloth(float lift)
        {
            float bring = Step(.158f, .447f);
            float press = Step(.454f, .592f);
            float twist = Mathf.Sin(28 * _phase) * Step(.38f, .549f) * (1 - Step(.706f, .818f));
            float settle = Step(.712f, .987f);
            var position = new Vector3(.057f - .034f * bring, -.062f + .092f * lift, -.146f - .049f * lift);
            position = Vector3.Lerp(position, GetSeat(0), settle);
            PlaceReceiver(position, Mathf.Lerp(181 + 19 * press + twist * 6, 172, settle));
            Vector3 rim = _frame.InverseTransformPoint(Funnel);
            var grip = new Vector3(-.111f, -.052f + lift * .139f, -.168f);
            grip = Vector3.Lerp(grip, rim + new Vector3(-.03f + .011f * twist, .132f - .119f * press, -.009f),
                bring);
            grip.y += .041f * Mathf.Sin(Mathf.PI * bring) + .008f * twist;
            Vector3 bottom = Vector3.Lerp(grip + new Vector3(.022f, -.103f, .012f),
                rim - Vector3.up * .01f, bring);
            Vector3 strip = grip - bottom;
            _gauze.SetLocalPositionAndRotation(bottom, Quaternion.LookRotation(strip, Vector3.back));
            _gauze.localScale = new Vector3(.926f - .412f * press, 1, strip.magnitude / .9f);
            var fold = new WristPose(GripDrawing.Pinch, grip, 31 - 43 * press, .014f, .47f);
            var rest = GetPocketGrip(fold, -1, 1);
            Right = fold.MoveTo(rest, settle);
            _rightTuck = settle;
            Spread = Mathf.Lerp(.25f + press * .115f, .116f, settle);
            FollowTools(Vector3.Lerp(grip, rim, bring), _phase, .93f, press * (1 - settle));
        }

        private void PlaceReceiver(Vector3 rim, float rotation)
        {
            _filter.SetLocalPositionAndRotation(rim, Quaternion.Euler(0, rotation, 0));
            _bottle.SetLocalPositionAndRotation(rim - Vector3.up * FilterHeight, Quaternion.Euler(0, 22, 0));
            Vector3 hold = _frame.InverseTransformPoint(_bottle.TransformPoint(0, .04f, 0));
            Left = new WristPose(GripDrawing.Fist, hold, 33, .045f);
        }

        private Vector3 GetSeat(float lift)
        {
            return new Vector3(.095f - .062f * lift, -.064f + .103f * lift, -.185f - .012f * lift);
        }

        private void Pour(float lift)
        {
            float aim = Step(.165f, .313f) * (1 - Step(.749f, .84f));
            float wet = Step(.313f, .381f) * (1 - Step(.687f, .748f));
            float tremble = Mathf.Sin(_phase * 27) * wet;
            Vector3 rim = GetSeat(lift);
            PlaceReceiver(rim, 172 + 168 * Step(.872f, .997f));
            _rightTuck = 1 - Mathf.InverseLerp(0, .189f, _phase) + Mathf.InverseLerp(.818f, .986f, _phase);
            float liftNeck = Ramp(_rightTuck, .079f, .31f) * (1 - Ramp(_rightTuck, .48f, .728f));
            Quaternion spin = Quaternion.Euler(0, 0, -6 - 101 * aim - 2.8f * tremble - 31 * liftNeck);
            var raised = new Vector3(-.115f, -.103f + .144f * lift, -.168f);
            Vector3 over = rim + new Vector3(-.009f, .109f + .003f * tremble, -.005f);
            Vector3 centre = Vector3.Lerp(raised, over - spin * new Vector3(0, .132f, 0), aim);
            centre.y += .023f * Mathf.Sin(Mathf.PI * aim);
            centre = GetPocketPosition(centre, -1, _rightTuck);
            _raw.SetLocalPositionAndRotation(centre, spin);
            if (wet > .008f)
            {
                _pour.gameObject.SetActive(true);
                Vector3 stream = Funnel - Mouth;
                _pour.SetPositionAndRotation(Mouth, Quaternion.FromToRotation(Vector3.up, stream));
                _pour.localScale = new Vector3(.816f * wet, stream.magnitude, .816f * wet);
            }

            Vector3 grip = _frame.InverseTransformPoint(Grip);
            var hold = new WristPose(GripDrawing.Fist, grip, 47 + 32 * aim, .048f);
            Right = GetPocketGrip(hold, -1, _rightTuck);
            Spread = .116f + .218f * aim;
            FollowTools(Vector3.Lerp(grip, rim, .67f + .27f * aim), _phase, .94f, aim);
        }
    }
}
