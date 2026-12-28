using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class PairTreatment : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _eye;
        private readonly MilaArm _right;
        private readonly MilaArm _left;
        private readonly Transform _offhand;
        private readonly Transform _fingers;
        private readonly Transform _clasp;
        private readonly Transform _pinch;
        private readonly Transform _glove;
        private readonly Transform _toolGrip;
        private readonly Transform _support;
        private readonly Transform _working;
        private readonly Transform _wrap;
        private readonly Transform _lock;
        private readonly Transform _ribbon;
        private readonly Transform _roll;
        private readonly Transform _dressing;
        private readonly Transform _vial;
        private readonly Transform _case;
        private readonly Transform _tablet;
        private float _phase;
        private Vector3 _chest;
        private Vector3 _elbow;
        private Vector3 _wrist;
        private bool _isPatient;
        private bool _isSelfCare;

        public PairTreatment(PropLibrary props, Transform rig, Transform eye, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • first aid").transform;
            _frame.SetParent(rig, false);
            _eye = eye;
            _right = right;
            _left = left;
            _offhand = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _offhand.localScale = new Vector3(-1, 1, 1);
            _fingers = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _clasp = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            _pinch = props.Add("MilaPinch", _frame, FieldRig.PartnerLayer);
            _glove = props.Add("OpenPalm", _frame, FieldRig.PartnerLayer);
            _toolGrip = props.Add("Pinch", _frame, FieldRig.PartnerLayer);
            _support = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            _working = props.Add("Sleeve", _frame, FieldRig.PartnerLayer);
            _wrap = props.Add("Wrap", _frame, FieldRig.PartnerLayer);
            _lock = props.Add("Fastener", _frame, FieldRig.PartnerLayer);
            _ribbon = props.Add("LooseBandage", _frame, FieldRig.PartnerLayer);
            _roll = props.Add("BandageRoll", _frame, FieldRig.PartnerLayer);
            _dressing = props.Add("DressingRoll", _frame, FieldRig.PartnerLayer);
            _vial = props.Add("MedicineVial", _frame, FieldRig.PartnerLayer);
            _case = props.Add("Blister", _frame, FieldRig.PartnerLayer);
            _tablet = props.Add("Tablet", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsSelfCare => IsVisible && _isSelfCare;
        public bool IsDispensing => _tablet.gameObject.activeInHierarchy;
        public bool IsHelpingHandVisible => _glove.gameObject.activeInHierarchy;
        public bool IsWrapped => _wrap.gameObject.activeInHierarchy;
        public bool IsSecured => _lock.gameObject.activeInHierarchy;
        public Vector3 Wrist => _wrist;
        public Vector3 Contact { get; private set; }
        public Transform Tool { get; private set; }

        public void Hide()
        {
            if (_frame.gameObject.activeSelf)
            {
                _frame.gameObject.SetActive(false);
            }
        }

        public void DressWound(ItemUse use, Vector3 chest, Vector3 lips)
        {
            _frame.gameObject.SetActive(true);
            _phase = use.Phase;
            _chest = chest;
            _isPatient = false;
            _isSelfCare = true;
            _glove.gameObject.SetActive(false);
            _toolGrip.gameObject.SetActive(false);
            _support.gameObject.SetActive(false);
            _working.gameObject.SetActive(false);
            _fingers.gameObject.SetActive(false);
            _offhand.gameObject.SetActive(true);
            float raise = Ramp(.017f, .264f) * (1 - Ramp(.831f, .993f));
            var rest = new Vector3(-.156f, -.39f, .117f);
            var held = new Vector3(.045f, -.151f, .266f);
            float dose = 0;
            if (use.Item == Item.Tablets)
            {
                held = new Vector3(-.072f, -.131f, .28f);
                dose = Ramp(.532f, .634f) * (1 - Ramp(.698f, .846f));
            }

            var tilt = Quaternion.Euler(-15, 58, 13);
            Vector3 near = chest + Vector3.Lerp(rest, held, raise);
            Quaternion finish = Quaternion.Euler(-47, 145, 8);
            Vector3 hold = lips - finish * new Vector3(.002f, .017f, .086f);
            _wrist = _frame.TransformPoint(Vector3.Lerp(near, hold, dose));
            _left.ReachFor(_chest - Vector3.right * .127f, _wrist, -.089f);
            _elbow = _left.Elbow;
            Vector3 forearm = _wrist - _elbow;
            Quaternion arm = Quaternion.LookRotation(forearm);
            Quaternion pose = Quaternion.Slerp(arm, _frame.rotation * tilt, raise * .532f);
            if (use.Item == Item.Tablets)
            {
                pose = Quaternion.Slerp(pose, _frame.rotation * finish, dose);
            }

            _offhand.SetPositionAndRotation(_wrist, pose);
            SetTool(use.Item);
        }

        public void Show(ItemUse use, bool isPatient, Vector3 chest)
        {
            _frame.gameObject.SetActive(true);
            _phase = use.Phase;
            _chest = chest;
            _isSelfCare = false;
            _isPatient = isPatient;
            float lift = Ramp(.032f, .293f) * (1 - Ramp(.773f, .984f));
            var reach = new Vector3(-.052f + .084f * lift, -.263f + .191f * lift, .263f + .192f * lift);
            reach.y += .015f * Mathf.Sin(Mathf.PI * lift);
            float eyeHeight = _frame.InverseTransformPoint(_eye.position).y;
            reach.y -= Mathf.Clamp((1.44f - eyeHeight) * .44f, 0, .173f) * lift;
            _wrist = _frame.TransformPoint(_chest + reach);
            bool isClose = (_frame.position - _eye.position).sqrMagnitude < 5.84f;
            bool isExtended = isClose && _phase > .076f && _phase < .939f;
            _glove.gameObject.SetActive(isExtended);
            _support.gameObject.SetActive(isExtended);
            _fingers.gameObject.SetActive(isPatient);
            _working.gameObject.SetActive(isPatient && isExtended);
            _toolGrip.gameObject.SetActive(isPatient && isExtended);

            if (isPatient)
            {
                PresentArm(lift);
            }
            else
            {
                HoldArm(lift);
            }

            SetTool(use.Item);

            if (isPatient && isExtended == false)
            {
                Tool.gameObject.SetActive(false);
            }
        }

        private void PresentArm(float lift)
        {
            _left.ReachFor(_chest - Vector3.right * .127f, _wrist, -.168f);
            _elbow = _left.Elbow;
            Vector3 axis = _wrist - _elbow;
            Quaternion forearm = Quaternion.LookRotation(axis);
            _offhand.SetPositionAndRotation(_wrist, forearm * Quaternion.Euler(12, -9, 21));
            Vector3 inner = Vector3.Lerp(_elbow, _wrist, .25f);
            Vector3 right = inner + _frame.TransformDirection(.126f, -.065f, .026f);
            _fingers.SetPositionAndRotation(right, _frame.rotation * Quaternion.Euler(-6, -89, 11));
            _right.ReachFor(_chest + Vector3.right * .127f, right, -.254f);
            Vector3 help = _wrist + _frame.TransformDirection(.079f, -.062f - .096f * (1 - lift), .064f);
            Quaternion spin = _frame.rotation * Quaternion.Euler(-4, 213, 139);
            _glove.SetPositionAndRotation(help, spin);
            _glove.localScale = Vector3.one * .86f;
            BindSleeve(_support, help, GetElbow(true));
        }

        private void HoldArm(float lift)
        {
            Vector3 dip = Vector3.down * ((1 - lift) * .281f);
            _wrist += dip;
            _elbow = GetElbow(true);
            Quaternion forearm = Quaternion.LookRotation(_wrist - _elbow);
            _glove.SetPositionAndRotation(_wrist, forearm * Quaternion.Euler(7, -13, -31));
            _glove.localScale = Vector3.one * .89f;
            BindSleeve(_support, _wrist, _elbow);
            Vector3 grip = _wrist + _frame.TransformDirection(-.074f, -.061f, -.077f);
            grip -= dip * .86f;
            Quaternion spin = _frame.rotation * Quaternion.Euler(-6, 39, 13);
            _offhand.SetPositionAndRotation(grip, spin);
            _left.ReachFor(_chest - Vector3.right * .127f, grip, -.174f);
        }

        private Vector3 GetElbow(bool isLeft)
        {
            float side = -.243f;

            if (isLeft)
            {
                side = .243f;
            }

            var offset = new Vector3(side, -.417f, -.06f);
            return _eye.position + _frame.TransformDirection(offset);
        }

        private void BindSleeve(Transform sleeve, Vector3 hand, Vector3 elbow)
        {
            Vector3 reach = hand - elbow;
            sleeve.SetPositionAndRotation(hand, Quaternion.LookRotation(reach));
            sleeve.localScale = new Vector3(.84f, .84f, reach.magnitude / .48f);
        }

        private float Ramp(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, _phase));
        }
    }
}
