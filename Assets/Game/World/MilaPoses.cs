using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses : IHandAction, System.IDisposable
    {
        private readonly Transform _frame;
        private readonly PaperActor _ink;
        private readonly Transform _observer;
        private readonly InkHands _hands;
        private readonly MilaCups _cups = new MilaCups();
        private readonly MilaFirearm _pistol;
        private readonly MilaFirearm _carbine;
        private IHandAction _action;
        private MilaMotion _motion;
        private float _fired = 1;
        private float _breath;

        public MilaPoses(PropLibrary props, PaperActor ink, Transform observer)
        {
            _ink = ink;
            _observer = observer;
            _frame = new GameObject("Mila • interaction points").transform;
            _frame.SetParent(ink.Pivot.parent, false);
            _pistol = new MilaFirearm(_frame, false);
            _carbine = new MilaFirearm(_frame, true);
            _hands = new InkHands(props, _frame, ink);
            Parcel = new MilaParcel(props, _hands);
            Pickup = new MilaPickup(props, _frame);
            Craft = new MilaCraft(props, _frame);
            _ink.AttachEquipment(this);
            _frame.gameObject.SetActive(false);
        }

        public MilaFirearm Weapon { get; private set; }
        public InkGesture Gesture => _hands.Gesture;
        public MilaParcel Parcel { get; }
        public MilaPickup Pickup { get; }
        public MilaCraft Craft { get; }
        public bool IsRelief { get; set; } = true;
        public float TimeAfterShot => _fired;
        public float ReloadPhase { get; private set; }

        public MilaMotion Motion
        {
            get
            {
                if (_frame.gameObject.activeInHierarchy)
                {
                    return _motion;
                }

                return MilaMotion.Free;
            }
        }

        public bool IsRaised
        {
            get
            {
                return _frame.gameObject.activeInHierarchy && Weapon != null;
            }
        }

        public void Hide()
        {
            if (_motion == MilaMotion.Free)
            {
                return;
            }

            _action?.Hide();
            _hands.Hide();
            _action = null;
            Weapon?.Hide();
            Weapon = null;
            _motion = MilaMotion.Free;
            _frame.gameObject.SetActive(false);
        }

        public void Reset()
        {
            Hide();
            _ink.SetFootOffset(Vector3.zero);
            _breath = 0;
            _fired = 1;
        }

        public void Dispose()
        {
            _hands.Dispose();
        }

        public void Advance(float dt)
        {
            _fired = Mathf.Min(1, _fired + dt);
            _breath = Mathf.Repeat(_breath + dt * 3.73f, Mathf.PI * 2);
        }

        public void Fire()
        {
            _fired = 0;
        }

        private void Begin(MilaMotion motion, Vector3 target, IHandAction action = null)
        {
            if (_action != action)
            {
                _action?.Hide();
                _hands.Hide();
                _action = action;
            }

            if (Weapon != null && motion != MilaMotion.Guard && motion != MilaMotion.Aim &&
                motion != MilaMotion.Reload && motion != MilaMotion.Switch && motion != MilaMotion.Push)
            {
                Weapon.Hide();
                Weapon = null;
            }

            if (_motion == MilaMotion.Free)
            {
                _frame.gameObject.SetActive(true);
            }

            _motion = motion;
            _frame.position = _ink.Pivot.position;
            Vector3 direction = Vector3.ProjectOnPlane(target - _ink.Pivot.position, Vector3.up);
            if (direction.sqrMagnitude > .0001f)
            {
                _frame.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private void BeginPair(MilaMotion motion, IHandAction action, PlayerAssist player)
        {
            Begin(motion, _observer.position, action);
            player.Align(_frame);
        }

        private void Draw(string pose, Vector4 stance, float size = 1, bool isFlipped = false, bool isCup = false)
        {
            _ink.ShowPose(pose, isFlipped, size, _frame.forward, stance, IsRelief, isCup);
        }

        private bool IsFacingLeft()
        {
            Vector3 toCamera = _observer.position - _ink.Pivot.position;
            return Vector3.Dot(Vector3.Cross(toCamera, Vector3.up), _frame.forward) < 0;
        }

        private float Ramp(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
        }
    }
}
