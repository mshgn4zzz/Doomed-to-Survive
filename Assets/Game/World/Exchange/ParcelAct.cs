using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        private const float StartStow = .787f;
        private const float EndStow = .947f;
        private Handover _gift;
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

        public WristPose Right { get; private set; }
        public WristPose Left { get; private set; }
        public Vector3 Centre { get; private set; }
        public Quaternion Spin { get; private set; }
        public float Size { get; private set; }
        public float Mechanism { get; private set; }
        public float Sway { get; private set; }
        public float Spread { get; private set; }
        public Vector4 Reaction { get; private set; }
        public Vector4 Gaze { get; private set; }
        public Vector4 Ears { get; private set; }
        public Vector3 Head { get; private set; }
        public float Tail { get; private set; }
        public Mood Feeling { get; private set; }
        public bool IsBlinking { get; private set; }
        public bool IsPistol { get; private set; }
        public bool IsCarbine { get; private set; }
        public bool IsStowed { get; private set; }
        public bool IsPresent { get; private set; }

        public void Sample(Handover gift, Vector3 viewer)
        {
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
            _tuck = Step(StartStow, EndStow);

            if (_gift.IsWeapon && _gift.Weapon.IsMelee == false)
            {
                _tuck = Step(.801f, .963f);
            }

            if (_gift.IsFromMila)
            {
                _rest = Ramp(_gift.Phase, .625f, .977f);
                _reach = Ramp(_gift.Phase, .038f, .259f);
                _tuck = 1 - Ramp(_gift.Phase, .041f, .572f);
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
            Spin = Quaternion.Euler(-8, -15, 2);
            if (_gift.IsWeapon)
            {
                WeaponId id = _gift.Weapon.Id;
                IsPistol = id == WeaponId.Pistol;
                IsCarbine = id == WeaponId.Carbine;
                if (_gift.Weapon.IsMelee)
                {
                    Centre += new Vector3(-.087f, -.063f, .019f);
                    Spin = Quaternion.Euler(-4, 22, -59);
                }
                else
                {
                    Centre += new Vector3(-.081f, .038f, .063f);
                    Spin = Quaternion.Euler(4, 79, -8);
                }
            }
            else if (_gift.IsBundle)
            {
                Centre += new Vector3(0, -.047f, .031f);
                Spin = Quaternion.Euler(-5, 6, 2);
            }
            else if (_gift.Item == Item.Broth || _gift.Item == Item.SweetDrink)
            {
                Spin = Quaternion.Euler(-1, -28, 1);
            }
            else if (_gift.Item == Item.Lamp)
            {
                Spin = Quaternion.Euler(7, 77, 12);
            }

            Right = new WristPose(GripDrawing.Cradle, Centre + new Vector3(-.025f, -.053f, 0), 15);
            Left = new WristPose(GripDrawing.Spread, Centre + new Vector3(.098f, .016f, .046f), 38);
        }

        private void Stow()
        {
            if (_gift.IsWeapon && IsPistol == false && _gift.Weapon.IsMelee == false)
            {
                SlingWeapon();
                return;
            }

            Vector3 socket = Quaternion.Inverse(Spin) * (Right.Contact - Centre);
            float drift = Mathf.Sin(_tuck * Mathf.PI);
            if (_gift.IsWeapon)
            {
                StowWeapon(drift);
            }
            else
            {
                StowProvision(drift);
            }

            Vector3 hand = Centre + Spin * socket * Size;
            float down = -67;
            float clearance = Right.Radius;
            GripDrawing hold = Right.Drawing;
            if (_gift.IsWeapon)
            {
                down = -36;
                clearance += .053f * drift;
                if (_tuck > .117f)
                {
                    hold = GripDrawing.Fist;
                }

                if (IsPistol == false)
                {
                    hand = Vector3.Lerp(hand, new Vector3(-.243f, -.16f, -.022f), Ramp(_tuck, .412f, .78f));
                }
            }
            else if (_gift.IsBundle || _gift.Item == Item.Bedroll)
            {
                hand = Vector3.Lerp(hand, Centre + new Vector3(-.027f, .052f, -.081f), _tuck);
            }

            Right = new WristPose(hold, hand, Mathf.LerpAngle(Right.Angle, down, _tuck), clearance);
            var other = new WristPose(GripDrawing.Brush, new Vector3(.128f, -.125f, -.108f), -33);
            Left = Left.MoveTo(other, Mathf.Clamp01(_tuck * 1.56f));
            _attention *= 1 - _tuck * .76f;
        }

        private void StowWeapon(float drift)
        {
            if (IsPistol)
            {
                Centre = Vector3.Lerp(Centre, new Vector3(-.185f, -.217f, .052f), _tuck);
                Centre += new Vector3(-.071f, .018f, -.057f) * drift;
                Quaternion grip = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(76, -8, -9);
                Quaternion lower = Quaternion.Euler(61, 93, -23);
                Spin = Quaternion.Slerp(Spin, lower, Ramp(_tuck, 0, .554f));
                Spin = Quaternion.Slerp(Spin, grip, Ramp(_tuck, .391f, 1));
                Size = Mathf.Lerp(Size, .82f, _tuck);
                return;
            }

            Vector3 side = new Vector3(-.064f, -.201f, .218f);
            Quaternion pocket = Quaternion.Euler(72, -21, 21);
            Spin = Quaternion.Slerp(Spin, pocket, _tuck);
            float arc = Ramp(_tuck, .095f, 1);
            Centre = Vector3.Lerp(Centre, side, arc);
            Centre += new Vector3(-.193f, -.057f, .014f) * drift;
        }

        private void StowProvision(float drift)
        {
            var side = new Vector3(-.051f, -.201f, .153f);
            Quaternion pocket = Quaternion.Euler(-9, -35, 38);
            float arc = -.118f;
            if (_gift.IsBundle || _gift.Item == Item.Bedroll)
            {
                side = new Vector3(-.047f, -.126f, .312f);
                pocket = Quaternion.Euler(6, -64, 13);
                arc = -.151f;
            }
            else if (_gift.Item == Item.Broth || _gift.Item == Item.SweetDrink)
            {
                pocket = Quaternion.Euler(2, 55, 2);
            }

            Centre = Vector3.Lerp(Centre, side, _tuck);
            Centre += new Vector3(arc, -.029f, -.043f) * drift;
            Spin = Quaternion.Slerp(Spin, pocket, _tuck);
        }

        private void Settle()
        {
            if (_tuck > 0)
            {
                Stow();
            }

            var firstRest = new WristPose(GripDrawing.Loose, new Vector3(-.212f, -.334f, -.046f), -88, .003f);
            var secondRest = new WristPose(GripDrawing.Loose, new Vector3(.213f, -.337f, -.046f), -87, .003f);
            if (_gift.IsFromMila == false)
            {
                float grip = 1 - Ramp(_gift.Phase, .426f, .591f);
                var open = new WristPose(GripDrawing.Spread, Right.Contact + new Vector3(-.039f, -.041f, .042f),
                    31, .009f);
                Right = Right.MoveTo(open, grip);
                open = new WristPose(GripDrawing.Loose, Left.Contact + new Vector3(.013f, -.039f, .03f), 23);
                Left = Left.MoveTo(open, grip);
            }

            Right = firstRest.MoveTo(Right, _reach * (1 - _rest));
            Left = secondRest.MoveTo(Left, _support * (1 - _rest));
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

        private float Ramp(float time, float start, float end)
        {
            float phase = Mathf.InverseLerp(start, end, time);
            return Mathf.SmoothStep(0, 1, phase);
        }
    }
}
