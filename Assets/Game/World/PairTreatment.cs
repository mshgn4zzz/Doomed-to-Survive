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
        private readonly PlayerSleeve _support;
        private readonly PlayerSleeve _working;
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
        private Vector3 _ready;
        private bool _isPatient;

        public PairTreatment(PropLibrary props, Transform rig, Transform eye)
        {
            _frame = new GameObject("Player • first aid").transform;
            _frame.SetParent(rig, false);
            _eye = eye;
            _glove = props.Add("OpenPalm", _frame, FieldRig.PartnerLayer);
            _toolGrip = props.Add("Pinch", _frame, FieldRig.PartnerLayer);
            _support = new PlayerSleeve(props, _frame, eye, true);
            _working = new PlayerSleeve(props, _frame, eye, false);
            _wrap = props.AddHeld("Wrap", _frame);
            _lock = props.AddHeld("Fastener", _frame);
            _ribbon = props.AddHeld("LooseBandage", _frame);
            _roll = props.AddHeld("BandageRoll", _frame);
            _dressing = props.AddHeld("DressingRoll", _frame);
            _vial = props.AddHeld("MedicineVial", _frame);
            _case = props.AddHeld("Blister", _frame);
            _tablet = props.AddHeld("Tablet", _frame);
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

        public void Present(ItemUse use, Vector3 wrist, Vector3 ready)
        {
            _ready = ready;
            Show(use, false, wrist, Vector3.zero);
        }

        public void Apply(ItemUse use, Vector3 wrist, Vector3 elbow)
        {
            Show(use, true, wrist, elbow);
        }

        public void GiveTablet(ItemUse use, Transform stage, Vector3 palm, Vector3 tablet)
        {
            _ready = stage.TransformPoint(tablet);
            Vector3 wrist = stage.TransformPoint(palm + new Vector3(.071f, -.011f, .029f));
            Vector3 elbow = wrist + stage.TransformDirection(.207f, -.053f, .113f);
            Show(use, true, wrist, elbow);
        }

        private void Show(ItemUse use, bool isPatient, Vector3 wrist, Vector3 elbow)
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
            _support.Show(isExtended);
            _working.Show(isPatient && isExtended);
            _toolGrip.gameObject.SetActive(isPatient && isExtended);

            if (isPatient)
            {
                if (use.Item == Item.Tablets)
                {
                    lift *= 1 - Ramp(.371f, .614f);
                }

                SupportWrist(lift);
            }
            else
            {
                PresentArm(lift);
            }

            SetTool(use.Item);
            if (isExtended == false)
            {
                _wrap.gameObject.SetActive(false);
                _lock.gameObject.SetActive(false);
                _ribbon.gameObject.SetActive(false);
                _tablet.gameObject.SetActive(false);
                if (isPatient)
                {
                    Tool.gameObject.SetActive(false);
                }
            }
        }

        private void SupportWrist(float lift)
        {
            Vector3 help = _wrist + _frame.TransformDirection(.162f, -.103f - .166f * (1 - lift), .034f);
            Vector3 direction = _frame.TransformDirection(-.777f, .156f, -.613f);
            Quaternion spin = Quaternion.LookRotation(direction, Vector3.down);
            _glove.SetPositionAndRotation(help, spin);
            _support.OfferWrist(_glove);
        }

        private void PresentArm(float lift)
        {
            _elbow = _eye.position + _frame.TransformDirection(.243f, -.417f, -.06f);
            _wrist = Vector3.Lerp(_elbow - _frame.forward * .247f, _wrist, lift);
            _glove.SetPositionAndRotation(_wrist, Quaternion.identity);
            _support.OfferWrist(_glove);
            _wrist = _glove.position;
            _elbow = _support.Elbow;
            Quaternion forearm = Quaternion.LookRotation(_wrist - _elbow);
            _glove.rotation = forearm * Quaternion.Euler(12, 21, 153);
        }

        private float Ramp(float from, float to)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, _phase));
        }
    }
}
