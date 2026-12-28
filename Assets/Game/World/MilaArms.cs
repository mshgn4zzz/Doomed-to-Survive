using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        private readonly Transform _frame;
        private readonly PaperActor _ink;
        private readonly Transform _observer;
        private readonly Transform _trigger;
        private readonly Transform _cradle;
        private readonly Transform _brace;
        private readonly Transform _loader;
        private readonly Transform _racker;
        private readonly MilaFirearm _pistol;
        private readonly MilaFirearm _carbine;
        private readonly MilaArm _right;
        private readonly MilaArm _left;
        private IHandAction _action;
        private float _fired = 1;
        private float _breath;
        private bool _isEmpty;
        private bool _isLow;
        private Vector3 _base;

        public MilaArms(PropLibrary props, PaperActor ink, Transform observer)
        {
            _ink = ink;
            _observer = observer;
            _frame = new GameObject("Mila • working grip").transform;
            _frame.SetParent(ink.Pivot.parent, false);
            _right = new MilaArm(props, _frame, 1);
            _left = new MilaArm(props, _frame, -1);
            _trigger = props.Add("MilaTrigger", _frame, FieldRig.PartnerLayer);
            _cradle = props.Add("MilaSupport", _frame, FieldRig.PartnerLayer);
            _brace = props.Add("MilaBrace", _frame, FieldRig.PartnerLayer);
            _loader = props.Add("MilaMagazine", _frame, FieldRig.PartnerLayer);
            _racker = props.Add("MilaPinch", _frame, FieldRig.PartnerLayer);
            _racker.gameObject.SetActive(false);
            _pistol = new MilaFirearm(props, _frame, false);
            _carbine = new MilaFirearm(props, _frame, true);
            Harness = new MilaHarness(props, _frame);
            Parcel = new MilaParcel(props, _frame, _right, _left);
            Care = new PairTreatment(props, _frame, _observer, _right, _left);
            Rescue = new RescueGrip(props, _frame, _observer, _right, _left);
            Gestures = new MilaGestures(props, _frame, _right, _left);
            Pickup = new MilaPickup(props, _frame, _right, _left);
            Cooking = new PairCooking(props, _frame, observer, _right, _left);
            Bedding = new MilaBedding(props, _frame, _right, _left);
            Craft = new MilaCraft(props, _frame, _right, _left);
            _ink.AttachArms(_frame.gameObject);
        }

        public MilaFirearm Weapon { get; private set; }
        public MilaFirearm Pistol => _pistol;
        public MilaFirearm Carbine => _carbine;
        public MilaHarness Harness { get; }
        public MilaParcel Parcel { get; }
        public PairTreatment Care { get; }
        public RescueGrip Rescue { get; }
        public MilaGestures Gestures { get; }
        public MilaPickup Pickup { get; }
        public PairCooking Cooking { get; }
        public MilaBedding Bedding { get; }
        public MilaCraft Craft { get; }
        public bool IsRelief { get; set; } = true;
        public float TimeAfterShot => _fired;
        public bool IsRaised
        {
            get
            {
                return _frame.gameObject.activeSelf && Weapon != null;
            }
        }

        public Transform LatchGrip => _racker;
        public MilaArm Left => _left;
        public MilaArm Right => _right;

        public void Reset()
        {
            ShowActivity(null);
            HideWeapons();
            _ink.SetFootOffset(Vector3.zero);
            _breath = 0;
            _fired = 1;
            _isEmpty = false;
        }

        public void Advance(float dt)
        {
            _fired = Mathf.Min(1, _fired + dt);
            _breath = Mathf.Repeat(_breath + dt * 3.73f, Mathf.PI * 2);
        }

        public void Fire(bool isEmpty)
        {
            _fired = 0;
            _isEmpty = isEmpty;
        }

        public void Aim(Vector3 target, bool isLow, bool isCarbine, float readiness, float step = -1)
        {
            float raised = Mathf.SmoothStep(0, 1, readiness);
            float time = _fired;
            float reach = .568f;
            float lateral = .018f;
            float angle = 13.43f;
            float stroke = .057f;

            if (isCarbine)
            {
                reach = .329f;
                lateral = .078f;
                angle = 6.31f;
                stroke = .045f;
                time *= 1.68f;
            }

            float recoil = Ramp(time, 0, .043f) * (1 - Ramp(time, .044f, .218f));
            float brake = Ramp(time, .148f, .214f) * (1 - Ramp(time, .214f, .328f));
            float snap = recoil - .241f * brake;
            float lean = raised * .043f - snap * .023f;
            float bend = -.016f * raised + .005f * recoil;
            float tuck = .018f * raised + .014f * snap;
            FaceTarget(target, isLow, isCarbine, lean, bend, tuck, step);
            float lift = .115f + .0034f * Mathf.Sin(_breath);
            Vector3 line = _base + new Vector3(lateral, lift, reach);
            line += (1 - raised) * new Vector3(.027f, -.181f, -.141f);
            Quaternion facing = TurnToward(target, line - _base);
            Quaternion motion = Quaternion.Euler((1 - raised) * 32 - angle * snap, recoil * .72f, -snap * 3.6f);
            line += new Vector3(0, .018f, -stroke) * snap;
            Weapon.SetBore(line, facing * motion);
            float slide = Ramp(_fired, 0, .019f) * (1 - Ramp(_fired, .022f, .078f));

            if ((_isEmpty || _isSlideOpen) && isCarbine == false)
            {
                slide = Ramp(_fired, 0, .021f);
            }

            Weapon.SetSlide(slide);
            Weapon.Magazine.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ShowHands(0, .044f + .11f * snap);
        }

        private void SetStance(Vector3 target, bool isLow, float lean, float bend, float tuck, float step,
            bool isHelping)
        {
            Vector3 forward = Vector3.ProjectOnPlane(target - _ink.Pivot.position, Vector3.up);
            if (forward.sqrMagnitude < .001f)
            {
                forward = _frame.forward;
            }

            _frame.rotation = Quaternion.LookRotation(forward, Vector3.up);
            _isLow = isLow;
            _base = new Vector3(0, 1.261f, .011f);
            float height = 1;
            string[] row = _ink.Views.Standing;
            Vector4 stride = Vector4.zero;

            if (isLow)
            {
                _base = new Vector3(0, .729f, .128f);
                row = _ink.Views.Crouch;
                height = .704f;
            }
            else if (step >= 0)
            {
                step = Mathf.Repeat(step, 4);
                row = _ink.Views.Walking[Mathf.FloorToInt(step)];
                height = .982f;
                stride = new Vector4(step, 1, 0, 0);
                float beat = Mathf.Sin((step - .5f) * Mathf.PI * .5f);
                _base = new Vector3(.012f * beat, 1.204f + .022f * beat * beat, .023f);
            }

            float scale = 1.77f * height;
            var stance = new Vector4(lean / scale, bend / scale, tuck / scale, height);
            if (isHelping)
            {
                stance.w = 2;
                if (isLow)
                {
                    stance.w = 3;
                }
            }

            _base += new Vector3(0, bend, lean);
            _ink.ShowDirection(row, forward, _observer.position, height, isRelief: IsRelief, stride: stride,
                stance: stance);
        }

        private void ShowActivity(IHandAction next)
        {
            if (_action == next)
            {
                return;
            }

            _action?.Hide();
            if (next != null)
            {
                HideWeapons();
            }

            _action = next;
        }

        private void HideWeapons()
        {
            if (Weapon == null && _trigger.gameObject.activeSelf == false)
            {
                return;
            }

            Weapon = null;
            Harness.Hide();
            _pistol.Frame.gameObject.SetActive(false);
            _carbine.Frame.gameObject.SetActive(false);
            _trigger.gameObject.SetActive(false);
            _brace.gameObject.SetActive(false);
            _loader.gameObject.SetActive(false);
            _racker.gameObject.SetActive(false);
            _cradle.gameObject.SetActive(false);
        }

        private void FaceTarget(Vector3 target, bool isLow, bool isCarbine, float lean, float bend, float tuck,
            float step = -1, bool isPassive = false)
        {
            SetStance(target, isLow, lean, bend, tuck, step, isPassive);
            ShowActivity(null);
            MilaFirearm next = _pistol;

            if (isCarbine)
            {
                next = _carbine;
            }

            if (next != Weapon)
            {
                _fired = 1;
                _isEmpty = false;
                Weapon = next;
                _trigger.gameObject.SetActive(true);
                _pistol.Frame.gameObject.SetActive(isCarbine == false);
                _carbine.Frame.gameObject.SetActive(isCarbine);
                _brace.gameObject.SetActive(isCarbine == false);
                _loader.gameObject.SetActive(false);
                _cradle.gameObject.SetActive(isCarbine);
            }
        }

        private void ShowHands(float load, float spread, float rack = 0)
        {
            CarryReserve();
            Transform gun = Weapon.Frame;
            _trigger.SetPositionAndRotation(gun.position, gun.rotation);
            _trigger.localScale = gun.localScale;
            Vector3 wrist = _trigger.TransformPoint(.037f, -.031f, -.099f);
            float halfWidth = .127f;

            if (_isLow)
            {
                halfWidth = .119f;
            }

            _right.ReachFor(_base + Vector3.right * halfWidth, wrist, spread);
            Transform support = _brace;
            Vector3 socket = new Vector3(-.053f, -.046f, -.091f);
            if (Weapon.IsCarbine)
            {
                support = _cradle;
                socket = new Vector3(-.032f, -.059f, -.092f);
            }

            Quaternion rest = gun.rotation;
            Vector3 grip = gun.TransformPoint(Weapon.Support);
            Vector3 position = Weapon.Magazine.TransformPoint(Weapon.Floorplate);
            Quaternion turn = Weapon.Magazine.rotation;
            bool isLoading = load >= .36f;
            bool isRacking = rack >= .419f;
            bool isSupporting = isLoading == false && isRacking == false;
            if (support.gameObject.activeSelf != isSupporting)
            {
                support.gameObject.SetActive(isSupporting);
            }

            if (_loader.gameObject.activeSelf != (isLoading && isRacking == false))
            {
                _loader.gameObject.SetActive(isLoading && isRacking == false);
            }

            if (_racker.gameObject.activeSelf != isRacking)
            {
                _racker.gameObject.SetActive(isRacking);
            }

            Vector3 scale = gun.localScale;
            if (isRacking)
            {
                support = _racker;
                socket = new Vector3(.087f, -.032f, -.072f);
                scale.x *= -1;
            }
            else if (isLoading)
            {
                support = _loader;
                socket = new Vector3(-.064f, -.063f, -.061f);
            }

            Vector3 reach = Vector3.Lerp(grip, position, load);
            reach += _frame.TransformDirection(-.089f, -.112f, .026f) * (load * (1 - load) * 4);
            Quaternion spin = Quaternion.Slerp(rest, turn, load);
            if (rack > 0)
            {
                reach = Vector3.Lerp(reach, Weapon.GetLatch(), rack);
                reach += gun.right * (-.092f * (rack * (1 - rack) * 4));
                spin = Quaternion.Slerp(spin, rest * Quaternion.Euler(3, -9, 17), rack);
            }

            support.SetPositionAndRotation(reach, spin);
            support.localScale = scale;
            wrist = support.TransformPoint(socket);
            _left.ReachFor(_base - Vector3.right * halfWidth, wrist, spread - .168f);
        }

        private float Ramp(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, (time - start) / (end - start));
        }
    }
}
