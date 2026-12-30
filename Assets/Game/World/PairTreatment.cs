using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class PairTreatment : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _eye;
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
        private Vector3 _elbow;
        private Vector3 _wrist;
        private bool _isPatient;

        public PairTreatment(PropLibrary props, Transform rig, Transform eye)
        {
            _frame = new GameObject("Player • first aid").transform;
            _frame.SetParent(rig, false);
            _eye = eye;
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

        public void Show(ItemUse use, bool isPatient, Vector3 wrist, Vector3 elbow)
        {
            _frame.gameObject.SetActive(true);
            _phase = use.Phase;
            _isPatient = isPatient;
            float lift = Ramp(.032f, .293f) * (1 - Ramp(.773f, .984f));
            _wrist = wrist;
            _elbow = elbow;
            bool isClose = (_frame.position - _eye.position).sqrMagnitude < 5.84f;
            bool isExtended = isClose && _phase > .076f && _phase < .939f;
            _glove.gameObject.SetActive(isExtended);
            _support.gameObject.SetActive(isExtended);
            _working.gameObject.SetActive(isPatient && isExtended);
            _toolGrip.gameObject.SetActive(isPatient && isExtended);

            if (isPatient)
            {
                SupportWrist(lift);
            }
            else
            {
                PresentArm(lift);
            }

            SetTool(use.Item);
            if (isPatient && isExtended == false)
            {
                Tool.gameObject.SetActive(false);
            }
        }

        private void SupportWrist(float lift)
        {
            Vector3 help = _wrist + _frame.TransformDirection(.079f, -.062f - .096f * (1 - lift), .064f);
            Quaternion spin = _frame.rotation * Quaternion.Euler(-4, 213, 139);
            _glove.SetPositionAndRotation(help, spin);
            _glove.localScale = Vector3.one * .86f;
            BindSleeve(_support, help, GetElbow(true));
        }

        private void PresentArm(float lift)
        {
            _elbow = GetElbow(true);
            _wrist = Vector3.Lerp(_elbow - _frame.forward * .247f, _wrist, lift);
            Quaternion forearm = Quaternion.LookRotation(_wrist - _elbow);
            _glove.SetPositionAndRotation(_wrist, forearm * Quaternion.Euler(7, -13, -31));
            _glove.localScale = Vector3.one * .89f;
            BindSleeve(_support, _wrist, _elbow);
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
