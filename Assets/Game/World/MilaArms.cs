using Landing.Application;
using Landing.Survival;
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
            _pistol = new MilaFirearm(props, _frame, false);
            _carbine = new MilaFirearm(props, _frame, true);
            Parcel = new MilaParcel(props, _frame, _right, _left);
            Care = new PairTreatment(props, _frame, _observer, _right, _left);
            Rescue = new RescueGrip(props, _frame, _observer, _right, _left);
            Gestures = new MilaGestures(props, _frame, _right, _left);
            Pickup = new MilaPickup(props, _frame, _right, _left);
            Cooking = new PairCooking(props, _frame, observer, _right, _left);
            _ink.AttachArms(_frame.gameObject);
        }

        public MilaFirearm Weapon { get; private set; }
        public MilaParcel Parcel { get; }
        public PairTreatment Care { get; }
        public RescueGrip Rescue { get; }
        public MilaGestures Gestures { get; }
        public MilaPickup Pickup { get; }
        public PairCooking Cooking { get; }
        public bool IsRelief { get; set; } = true;
        public float TimeAfterShot => _fired;
        public bool IsRaised
        {
            get
            {
                return _frame.gameObject.activeSelf && Weapon != null;
            }
        }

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
            Vector3 axis = _frame.InverseTransformPoint(target) - line;
            axis.z = Mathf.Max(.19f, axis.z);
            axis.y = Mathf.Clamp(axis.y, -axis.z * .737f, axis.z * .934f);
            Quaternion facing = Quaternion.LookRotation(axis);
            Quaternion motion = Quaternion.Euler((1 - raised) * 32 - angle * snap, recoil * .72f, -snap * 3.6f);
            line += new Vector3(0, .018f, -stroke) * snap;
            Weapon.SetBore(line, facing * motion);
            float slide = Ramp(_fired, 0, .019f) * (1 - Ramp(_fired, .022f, .078f));

            if (_isEmpty && isCarbine == false)
            {
                slide = Ramp(_fired, 0, .021f);
            }

            Weapon.SetSlide(slide);
            Weapon.Magazine.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ShowHands(0, .044f + .11f * snap);
        }

        public void TakeSupply(SupplyPoint point, float phase, bool isLow)
        {
            ShowActivity(Pickup);
            Pickup.Prepare(point);
            Vector3 delta = Pickup.Target - _frame.parent.position;
            Vector3 ahead = Vector3.ProjectOnPlane(delta, Vector3.up);
            float distance = ahead.magnitude;
            float lean = Ramp(phase, 0, .471f) * (1 - Ramp(phase, .57f, .941f));
            float length = .019f + Mathf.Clamp(.052f + (distance - .59f) * .278f, .043f, .244f) * lean;
            float lift = Mathf.Clamp((delta.y - 1.247f) * .642f, -.176f, .069f);
            float tilt = .048f;
            float overhang = Mathf.Max(0, distance - .783f);

            if (isLow)
            {
                lift = Mathf.Clamp(delta.y - .47f, -.132f, .042f);
                length = .018f + Mathf.Clamp(distance - .504f, .044f, .182f) * lean;
                tilt = .047f;
                overhang = Mathf.Max(0, distance - .732f);
            }
            else if (delta.y > 1.476f)
            {
                tilt = -.034f;
                overhang += Mathf.InverseLerp(1.476f, 1.704f, delta.y) * .071f;
            }

            if (point.Station == Station.Weapon)
            {
                overhang = Mathf.Max(0, distance - .621f);
                length = .027f + .117f * lean;
            }

            float advance = Mathf.Min(.431f, overhang) * Ramp(phase, 0, .361f) * (1 - Ramp(phase, .659f, 1));
            _ink.SetFootOffset(ahead.normalized * advance);
            SetStance(Pickup.Target, isLow, length, lift * lean, tilt * lean, -1, true);
            Pickup.PickUp(_base, phase, isLow);
            float blink = Ramp(phase, .132f, .224f) * (1 - Ramp(phase, .238f, .307f));
            _ink.React(Mood.Listening, 0, phase, blink > .578f);
        }

        public void Converse(Mood mood, float elapsed, float utterance, bool isListening, bool isPlanning)
        {
            Gestures.Play(mood, elapsed, utterance, isListening, isPlanning);
            Vector3 body = Gestures.Body;
            SetStance(_observer.position, false, body.x, body.y, body.z, -1, true);
            ShowActivity(Gestures);
            Gestures.Place(_base);
        }

        public void Share(Handover gift, float mouth, float step)
        {
            float lift = Ramp(gift.Phase, .048f, .525f);
            float release = Ramp(gift.Phase, .642f, .97f);
            float reach = lift * (1 - release);
            SetStance(_observer.position, false, .017f + reach * .092f, -.013f - .034f * reach,
                .025f + .029f * reach, step, true);
            ShowActivity(Parcel);
            Parcel.Show(gift, _base, lift, release);
            Mood mood = Mood.Grateful;
            if (gift.IsFromMila)
            {
                mood = Mood.Relieved;
            }

            _ink.React(mood, mouth, gift.Phase * .67f);
        }

        public void PrepareMeal(SharedMeal meal, float mouth, float step)
        {
            float phase = meal.Phase;
            float lift = Ramp(phase, 0, .205f) * (1 - Ramp(phase, .804f, .987f));
            float inspect = Ramp(phase, .135f, .506f) * (1 - Ramp(phase, .611f, .83f));
            float height = Mathf.Max(0, _frame.position.y + 1.495f - _observer.position.y);
            float crouch = Mathf.Min(.164f, height * .37f) * lift;
            SetStance(_observer.position, false, .021f + .076f * lift, -.033f - .035f * inspect - crouch,
                .037f + .056f * inspect, step, true);
            ShowActivity(Cooking);
            Cooking.Show(meal, _base);
            Mood mood = Mood.Listening;
            if (meal.IsMade)
            {
                mood = Mood.Grateful;
            }

            _ink.React(mood, mouth, phase * 3.42f, phase > .67f && phase < .698f);
        }

        public void TreatSelf(ItemUse use, Vector3 direction, float opening)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, .039f, .332f) * (1 - Ramp(phase, .718f, .98f));
            float pain = Ramp(phase, .642f, .736f) * (1 - Ramp(phase, .746f, .823f));
            float take = 0;
            if (use.Item == Item.Tablets)
            {
                take = Ramp(phase, .519f, .616f) * (1 - Ramp(phase, .673f, .825f));
            }

            float tuck = .018f + .038f * lift - .029f * take;
            float lean = .022f + lift * .054f - .026f * pain;
            SetStance(_frame.position + direction, false, lean, -.03f - .018f * lift + .024f * pain,
                tuck, -1, true);
            ShowActivity(Care);
            Vector3 lips = _base + new Vector3(.003f, .166f - .49f * tuck, .118f + tuck);
            Care.DressWound(use, _base, lips);
            Mood expression = Mood.Exhausted;
            if (phase > .815f)
            {
                expression = Mood.Relieved;
            }

            bool isBlinking = pain > .71f || take > .843f;
            float mouth = Mathf.Max(opening, Mathf.Max(take * .52f, pain * .41f));
            _ink.React(expression, mouth, phase * 2.22f, isBlinking);
        }

        public void TakeMeal(ItemUse use, Vector3 direction)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, .124f, .37f) * (1 - Ramp(phase, .766f, .957f));
            float sip = Ramp(phase, .408f, .573f) * (1 - Ramp(phase, .675f, .81f));
            float tuck = .018f + .037f * lift - .049f * sip;
            float lean = .016f + lift * .059f - .04f * sip;
            SetStance(_frame.position + direction, false, lean, -.013f - .024f * lift + .023f * sip,
                tuck, -1, true);
            ShowActivity(Parcel);

            float height = .147f;
            if (use.Item == Item.Stew || use.Item == Item.Broth)
            {
                height = .156f;
            }

            Vector3 lips = _base + new Vector3(.003f, height - .49f * tuck, .118f + tuck);
            Parcel.TakeMeal(use, _base, lips);
            float open = Ramp(phase, .457f, .535f) * (1 - Ramp(phase, .598f, .661f));
            bool isBlinking = phase > .573f && phase < .685f;
            _ink.React(Mood.Listening, .555f * open, phase * 1.94f, isBlinking);
        }

        public void Treat(ItemUse use, bool isPatient, float step, float mouth)
        {
            float lift = Ramp(use.Phase, .025f, .29f) * (1 - Ramp(use.Phase, .781f, .969f));
            float pull = Ramp(use.Phase, .545f, .646f) * (1 - Ramp(use.Phase, .686f, .79f));
            SetStance(_observer.position, false, .013f + lift * .082f - pull * .021f,
                -.015f - .043f * lift, .008f + .016f * lift, step, true);
            ShowActivity(Care);
            Care.Show(use, isPatient, _base);
            Mood mood = Mood.Worried;
            if (isPatient)
            {
                mood = Mood.Exhausted;
            }

            if (use.IsApplied)
            {
                mood = Mood.Relieved;
            }

            _ink.React(mood, mouth, use.Phase * 2.8f);
        }

        public void Lift(bool isLiftingPlayer, float phase, float mouth)
        {
            float reach = Ramp(phase, .03f, .29f);
            float pull = Ramp(phase, .38f, .89f);
            float release = Ramp(phase, .886f, 1);
            float strain = Mathf.Sin(phase * 28) * .006f;
            float push = .029f + .085f * reach - .078f * pull;
            float bend = -.049f * reach + .078f * pull + strain;
            if (isLiftingPlayer == false)
            {
                push = .035f + .079f * pull;
                bend = -.102f + .134f * pull + strain;
            }

            SetStance(_observer.position, true, push, bend, .019f * reach, -1, true);
            ShowActivity(Rescue);
            Rescue.Show(isLiftingPlayer, _base, phase, reach, pull, release);
            Mood mood = Mood.Exhausted;
            if (isLiftingPlayer)
            {
                mood = Mood.Worried;
            }

            _ink.React(mood, Mathf.Max(mouth, Mathf.Max(0, strain) * 55), phase * 2.45f);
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
            _pistol.Frame.gameObject.SetActive(false);
            _carbine.Frame.gameObject.SetActive(false);
            _trigger.gameObject.SetActive(false);
            _brace.gameObject.SetActive(false);
            _loader.gameObject.SetActive(false);
            _cradle.gameObject.SetActive(false);
        }

        private void FaceTarget(Vector3 target, bool isLow, bool isCarbine, float lean, float bend, float tuck,
            float step = -1)
        {
            SetStance(target, isLow, lean, bend, tuck, step, false);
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

        private void ShowHands(float load, float spread)
        {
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

            if (support.gameObject.activeSelf == isLoading)
            {
                support.gameObject.SetActive(isLoading == false);
                _loader.gameObject.SetActive(isLoading);
            }

            if (isLoading)
            {
                support = _loader;
                socket = new Vector3(-.064f, -.063f, -.061f);
            }

            Vector3 reach = Vector3.Lerp(grip, position, load);
            reach += _frame.TransformDirection(new Vector3(-.089f, -.112f, .026f)) * (load * (1 - load) * 4);
            support.SetPositionAndRotation(reach, Quaternion.Slerp(rest, turn, load));
            support.localScale = gun.localScale;
            wrist = support.TransformPoint(socket);
            _left.ReachFor(_base - Vector3.right * halfWidth, wrist, spread - .168f);
        }

        private float Ramp(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, (time - start) / (end - start));
        }
    }
}
