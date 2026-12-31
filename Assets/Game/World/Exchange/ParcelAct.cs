using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct : InkGesture
    {
        private const float StartStow = .747f;
        private const float EndStow = .967f;
        private Handover _gift;
        private Pose _storage;
        private Vector3 _eye;
        private float _time;
        private float _pull;
        private float _reach;
        private float _support;
        private float _rest;
        private float _tuck;
        private float _attention;
        private float _lift;
        private float _tilt;
        private float _wag;
        private float _perk;
        private float _surprise;
        private float _wink;
        private float _mouth;
        private float _strength;
        private float _lick;

        public Vector3 Centre { get; private set; }
        public Quaternion Spin { get; private set; }
        public float Size { get; private set; }
        public float Mechanism { get; private set; }
        public float Sway { get; private set; }
        public bool IsPistol { get; private set; }
        public bool IsCarbine { get; private set; }
        public bool IsStowed { get; private set; }
        public bool IsPresent { get; private set; }
        public override float Reach => _reach * (1 - _rest);
        public override float Support => _support * (1 - _rest);

        public void Sample(Handover gift, Vector3 viewer, Pose storage)
        {
            _storage = storage;
            _gift = gift;
            _eye = viewer;
            ResetPose();
            SetContact();
            if (gift.IsWeapon)
            {
                InspectWeapon(gift.Weapon.Id);
            }
            else if (gift.IsBundle)
            {
                Haul();
            }
            else
            {
                InspectSupply(gift.Item);
            }

            Settle();
            React();
        }

        private void ResetPose()
        {
            _time = _gift.Reaction;
            if (_gift.IsInventory == false && _gift.IsFromMila == false)
            {
                _time = .192f * Ramp(_gift.Phase, Handover.Contact, .973f);
            }

            _pull = Step(0, .185f);
            _reach = Ramp(_gift.Phase, .132f, .564f);
            _rest = Step(.907f, 1);
            if (_gift.IsBundle)
            {
                _tuck = Mathf.InverseLerp(.716f, .969f, _time);
            }
            else if (_gift.Item == Item.Bedroll)
            {
                _tuck = Step(.732f, .951f);
            }
            else if (_gift.IsWeapon == false)
            {
                _tuck = Mathf.InverseLerp(.745f, .963f, _time);
                _rest = Step(.934f, 1);
            }
            else if (_gift.Weapon.IsMelee)
            {
                _tuck = Step(StartStow, EndStow);
            }
            else if (_gift.Weapon.Id == WeaponId.Pistol)
            {
                _tuck = Mathf.InverseLerp(.779f, .973f, _time);
                _rest = Step(.944f, 1);
            }
            else
            {
                _tuck = Step(.801f, .963f);
            }

            if (_gift.IsFromMila)
            {
                _rest = Ramp(_gift.Phase, .625f, .977f);
                _tuck = 1 - Ramp(_gift.Phase, .056f, .538f);
                _reach = Ramp(_gift.Phase, .007f, .185f);
                if (_gift.IsWeapon)
                {
                    _reach = Ramp(_gift.Phase, .007f, .158f);
                }

                if (_gift.IsWeapon && _gift.Weapon.Id == WeaponId.Pistol)
                {
                    _tuck = 1 - Mathf.InverseLerp(.077f, .549f, _gift.Phase);
                }

                if (_gift.IsInventory == false)
                {
                    _tuck *= .42f;
                    _reach = 1;
                }
            }

            _support = _reach;
            _attention = _reach * (1 - _rest);
            _lift = -.007f * _attention;
            _tilt = -.032f * _reach;
            _perk = .168f * _attention;
            _wag = .076f * _attention;
            _mouth = 0;
            _strength = 0;
            _lick = 0;
            _surprise = 0;
            _wink = 0;
            Sway = 0;
            Spread = 0;
            Mechanism = 0;
            Size = 1;
            IsPistol = false;
            IsCarbine = false;
            IsBlinking = false;
            IsStowed = _tuck >= .995f;
            IsPresent = _gift.IsFromMila != _gift.IsAccepted && IsStowed == false;
            Feeling = Mood.Grateful;
            if (_gift.IsFromMila)
            {
                Feeling = Mood.Relieved;
            }
        }

        private void SetContact()
        {
            float low = Mathf.Clamp((.357f - _eye.y) * .334f, 0, .127f);
            float extension = Mathf.Clamp((-_eye.z - .48f) * .81f, .167f, .342f);
            Centre = new Vector3(-.003f, .029f - low, -extension);
            Spin = Quaternion.Euler(-14, -27, 4);
            if (_gift.IsWeapon)
            {
                WeaponId id = _gift.Weapon.Id;
                IsPistol = id == WeaponId.Pistol;
                if (IsPistol)
                {
                    Size = MilaStowage.PistolScale;
                }
                else if (_gift.Weapon.IsMelee == false)
                {
                    Size = MilaStowage.RifleScale;
                }

                IsCarbine = id == WeaponId.Carbine;
                if (_gift.Weapon.IsMelee)
                {
                    Size = .827f;
                    Centre += new Vector3(-.047f, -.039f, .058f);
                    Spin = Quaternion.Euler(-4, 22, -59);
                }
                else
                {
                    Centre += new Vector3(-.047f, .034f, .072f);
                    Spin = Quaternion.Euler(6, 67, -12);
                }
            }
            else if (_gift.IsBundle)
            {
                Size = .854f;
                Centre += new Vector3(0, -.069f, .057f);
                Spin = Quaternion.Euler(-5, 6, 2);
            }
            else if (_gift.Item == Item.Broth || _gift.Item == Item.SweetDrink)
            {
                Spin = Quaternion.Euler(-1, -28, 1);
            }
            else if (_gift.Item == Item.Bedroll)
            {
                Size = .827f;
                Spin = Quaternion.Euler(1, 8, 3);
                Centre += new Vector3(0, .016f, .039f);
            }
            else if (_gift.Item == Item.Lamp)
            {
                Spin = Quaternion.Euler(7, 77, 12);
            }

            Right = new WristPose(GripDrawing.Cradle, Centre + new Vector3(-.025f, -.053f, 0), 15);
            Left = new WristPose(GripDrawing.Spread, Centre + new Vector3(.098f, .016f, .046f), 38);
        }

        private void Settle()
        {
            if (_tuck > 0)
            {
                Stow();
            }

            var firstRest = new WristPose(GripDrawing.Rest, new Vector3(-.207f, -.298f, 0), -88, .003f);
            var secondRest = new WristPose(GripDrawing.Rest, new Vector3(.211f, -.298f, 0), -88, .003f);
            if (_gift.IsFromMila == false)
            {
                float grip = 1 - Ramp(_gift.Phase, .426f, .591f);
                var open = new WristPose(GripDrawing.Spread, Right.Contact + new Vector3(-.01f, -.025f, .036f),
                    31, .009f);
                Right = Right.MoveTo(open, grip);
                open = new WristPose(GripDrawing.Loose, Left.Contact + new Vector3(-.004f, -.023f, .037f), 23);
                Left = Left.MoveTo(open, grip);
            }

            Right = firstRest.MoveTo(Right, Reach);
            Left = secondRest.MoveTo(Left, Support);
        }

        private void React()
        {
            float turn = Mathf.Clamp(Centre.x * 17, -3.1f, 3.1f) * _attention;
            float down = Mathf.Clamp(4.14f - 10.4f * Centre.y, -1.4f, 3.65f);
            Reaction = new Vector4(_surprise, _wink, _mouth, _strength);
            Gaze = new Vector4(turn, down * _attention, _lick, 0);
            float look = (1 - _rest) * _reach;
            float angle = (_tilt + turn * .019f) * look;
            Head = new Vector3(turn * .0016f, _lift * look, angle);
            float perk = 6.42f * _perk;
            Ears = new Vector4(perk * .72f - angle * 9, perk + angle * 7, .45f * perk, -turn * .41f);
            Tail = Mathf.Sin(_gift.Progress * 21 - .24f) * _wag * look;
        }

        private void Place(Vector3 point, Quaternion rotation)
        {
            Centre = Vector3.Lerp(Centre, point, _pull);
            Spin = Quaternion.Slerp(Spin, rotation, _pull);
        }

        private Vector3 At(float x, float y, float z)
        {
            return Centre + Spin * new Vector3(x, y, z) * Size;
        }

        private void Smile(float strength)
        {
            _mouth = 2;
            _strength = strength;
        }

        private void Widen(float surprise)
        {
            _surprise = surprise;
            _mouth = 1;
            _strength = surprise;
            _perk += surprise;
        }

        private void Taste(float amount, float sweep)
        {
            _mouth = 3;
            _strength = amount;
            _lick = sweep;
            _wag += amount * .12f;
        }

        private float Step(float start, float stop)
        {
            return Ramp(_time, start, stop);
        }

        private float Beat(float begin, float top, float leave, float end)
        {
            return Step(begin, top) * (1 - Step(leave, end));
        }
    }
}
