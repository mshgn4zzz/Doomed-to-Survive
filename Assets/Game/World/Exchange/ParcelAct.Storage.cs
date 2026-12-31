using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        public override float GetArmRoom(float side)
        {
            if (IsPistol && side < 0)
            {
                return .807f * Ramp(_tuck, .15f, .437f) * (1 - Ramp(_tuck, .75f, .98f));
            }

            if (side < 0 && _gift.IsWeapon)
            {
                return .741f * Ramp(_tuck, 0, .144f) * (1 - Ramp(_tuck, .228f, .449f));
            }

            if (_gift.IsBundle == false && _gift.Item != Item.Bedroll)
            {
                if (side < 0 && _gift.IsWeapon == false)
                {
                    float move = .74f * Ramp(_tuck, 0, .223f);
                    if (_gift.IsInventory == false && _gift.Item == Item.SweetDrink)
                    {
                        move = .888f * Ramp(_time, .642f, .778f);
                    }

                    return move * (1 - Ramp(_tuck, .367f, .667f));
                }

                return 0;
            }

            float hold = 1 - Ramp(_tuck, .075f, .524f);
            if (side > 0)
            {
                hold = 1 - Ramp(_tuck, .025f, .36f);
            }

            float width = .77f;
            if (_gift.IsBundle == false)
            {
                width = 1;
            }

            return width * hold;
        }

        public override float GetWrap(float side)
        {
            if (side < 0 && _gift.IsWeapon && _gift.Weapon.IsMelee == false && IsPistol == false)
            {
                return Ramp(_tuck, .018f, .095f);
            }

            if (side > 0 || _gift.IsWeapon)
            {
                return 0;
            }

            return Ramp(_tuck, .043f, .238f);
        }

        private void Stow()
        {
            if (_gift.IsWeapon && IsPistol == false && _gift.Weapon.IsMelee == false)
            {
                SlingWeapon();
                return;
            }

            if (_gift.IsBundle || _gift.Item == Item.Bedroll)
            {
                CarryLoad();
                return;
            }

            if (_gift.IsWeapon == false)
            {
                StowProvision();
                return;
            }

            Vector3 socket = Quaternion.Inverse(Spin) * (Right.Contact - Centre) / Size;
            float drift = Mathf.Sin(_tuck * Mathf.PI);
            StowWeapon();
            Vector3 hand = Centre + Spin * socket * Size;
            float down = -36;
            float clearance = Right.Radius + .053f * drift;
            GripDrawing hold = Right.Drawing;
            if (_tuck > .117f)
            {
                hold = GripDrawing.Fist;
            }

            if (IsPistol == false)
            {
                hand = Vector3.Lerp(hand, Centre + new Vector3(.016f, .016f, -.018f),
                    Ramp(_tuck, .213f, .51f));
            }

            float release = Ramp(_tuck, .811f, .977f);
            if (IsPistol)
            {
                release = Ramp(_tuck, .753f, .995f);
            }

            var relax = new WristPose(GripDrawing.Loose, new Vector3(-.137f, -.224f, -.087f), -51, .017f);
            var clasp = new WristPose(hold, hand, Mathf.LerpAngle(Right.Angle, down, _tuck), clearance);
            Right = clasp.MoveTo(relax, release);
            var other = new WristPose(GripDrawing.Loose, new Vector3(.071f, -.081f, -.127f), 13);
            Left = Left.MoveTo(other, Mathf.Clamp01(_tuck * 1.56f));
            _attention *= 1 - _tuck * .76f;
        }

        private void CarryLoad()
        {
            bool isBasket = _gift.IsBundle;
            Vector3 side = new Vector3(-.052f, -.189f, .479f);
            float across = Ramp(_tuck, 0, .56f);
            float store = Ramp(_tuck, .81f, 1);
            float reach = Ramp(_tuck, .061f, .52f);
            float lift = Ramp(_tuck, .055f, .251f);
            float release = Ramp(_tuck, .789f, .978f);
            float open = Mathf.Sin(Mathf.PI * _tuck);
            float angle = -84;
            if (isBasket)
            {
                angle = -61;
                side.y = -.264f;
                side.z = .537f;
            }

            float bend = .382f;
            float swivel = 0;
            var outer = new Vector3(-.376f, -.113f, Centre.z);
            if (isBasket)
            {
                bend = .348f;
                swivel = .161f;
                store = Ramp(_tuck, .786f, 1);
                outer.x = -.386f;
                outer.y = -.152f;
                release = Ramp(_tuck, .738f, .941f);
                outer.y -= .079f * Ramp(_tuck, .497f, .694f);
            }

            Centre = Vector3.Lerp(Centre, outer, across);
            Centre += Vector3.down * (.012f * Mathf.Sin(Mathf.PI * across));
            Vector3 point = Vector3.Lerp(Centre, side, store);
            point.z = Mathf.Lerp(Centre.z, side.z, Ramp(_tuck, bend, .964f));
            point.z -= .023f * open;
            if (isBasket == false)
            {
                point.y -= .123f * Ramp(_tuck, .477f, .697f);
                point.y += Mathf.Max(-point.z, 0) * .168f * Ramp(_tuck, .201f, .54f);
            }

            Centre = TuckToBelt(point);
            Spin = Quaternion.Slerp(Spin, Quaternion.Euler(2, angle, -7), Ramp(_tuck, swivel, .741f));
            if (isBasket)
            {
                var brim = new WristPose(GripDrawing.Pinch, At(.039f, .079f, -.096f), -31, .038f);
                Right = Right.MoveTo(brim, Ramp(_tuck, 0, .198f));
            }
            else
            {
                Vector3 grip = Centre + new Vector3(.009f, .065f, -.045f) * Size;
                grip += new Vector3(.058f * open, -.013f, -.033f * open);
                grip.y -= .028f * open;
                var grab = new WristPose(GripDrawing.Fist, grip, -64, .094f);
                Vector3 pinch = Centre + new Vector3(-.082f, -.046f, -.084f) * Size;
                var lead = new WristPose(Right.Drawing, pinch, 16, .081f);
                Right = Right.MoveTo(lead, Mathf.InverseLerp(0, .12f, _tuck));
                Right = Right.MoveTo(grab, lift);
            }

            var pointOnHip = new Vector3(-.227f, -.268f, -.047f);
            if (isBasket)
            {
                pointOnHip = new Vector3(-.206f, -.236f, -.016f);
            }

            var relax = new WristPose(GripDrawing.Rest, pointOnHip, -84, .017f);
            Right = Right.MoveTo(relax, release);
            var clear = new WristPose(GripDrawing.Brush, new Vector3(.078f, -.094f, -.234f), 21, .044f);
            var rest = new WristPose(GripDrawing.Loose, new Vector3(.146f, -.184f, -.094f), -48, .012f);
            Left = Left.MoveTo(clear, Ramp(_tuck, 0, .223f)).MoveTo(rest, reach);
            Spread += .449f * open;
            _attention *= 1 - _tuck * .76f;
        }

        private void StowWeapon()
        {
            if (IsPistol)
            {
                float line = Ramp(_tuck, 0, .528f);
                float close = Ramp(_tuck, .478f, .919f);
                Vector3 target = _storage.position;
                Vector3 entry = target - _storage.forward * (.21f * Size);
                Centre = Vector3.Lerp(Centre, entry, line);
                Centre += new Vector3(-.097f, .013f, -.017f) * Mathf.Sin(Mathf.PI * line);
                Centre = Vector3.Lerp(Centre, target, close);
                Quaternion lower = Quaternion.Euler(61, 93, -23);
                Spin = Quaternion.Slerp(Spin, lower, Ramp(_tuck, 0, .314f));
                Spin = Quaternion.Slerp(Spin, _storage.rotation, Ramp(_tuck, .136f, .516f));
                return;
            }

            Vector3 side = new Vector3(-.064f, -.31f, .498f);
            Quaternion pocket = Quaternion.Euler(64, -8, 11);
            Spin = Quaternion.Slerp(Spin, pocket, _tuck);
            var outboard = new Vector3(-.382f, -.201f, -.219f);
            Vector3 position = Vector3.Lerp(Centre, outboard, Ramp(_tuck, .016f, .571f));
            position.y -= .032f * Ramp(_tuck, 0, .171f) * (1 - Ramp(_tuck, .214f, .413f));
            position.y -= .063f * Ramp(_tuck, .496f, .745f);
            position.z = Mathf.Lerp(position.z, side.z, Ramp(_tuck, .372f, .91f));
            Centre = TuckToBelt(Vector3.Lerp(position, side, Ramp(_tuck, .8f, .984f)));
        }

        private Vector3 GetHoldAtHip()
        {
            switch (_gift.Item)
            {
                case Item.Water:
                case Item.RawWater:
                    return new Vector3(.009f, .036f, -.012f);

                case Item.Cloth:
                case Item.Medkit:
                    return new Vector3(.011f, .008f, -.017f);

                case Item.Tablets:
                case Item.Tape:
                case Item.Dressing:
                case Item.Bandage:
                case Item.Scrap:
                    return new Vector3(.004f, .002f, -.006f);

                default:
                    return new Vector3(.008f, .008f, -.013f);
            }
        }

        private void StowProvision()
        {
            float shift = Ramp(_tuck, .132f, .676f);
            float loosen = Ramp(_tuck, 0, .423f);
            Vector3 socket = Quaternion.Inverse(Spin) * (Right.Contact - Centre);
            Centre = GetPocketPosition(Centre, -1, _tuck);
            float pitch = Mathf.Clamp((_eye.y + .159f) / Mathf.Max(.674f, -_eye.z), .044f, .667f);
            float distance = Mathf.Max(-Centre.z - .205f, 0);
            float lift = distance * pitch * 1.382f * Ramp(_tuck, .073f, .474f);
            Centre += Vector3.up * (lift - .097f * Ramp(_tuck, .638f, .827f));
            Quaternion angle = Quaternion.Euler(-9, -49, -19);
            bool isCup = _gift.Item == Item.Broth || _gift.Item == Item.SweetDrink;
            if (isCup)
            {
                angle = Quaternion.Euler(2, -54, 2);
                float carry = Ramp(_tuck, .117f, .461f) * (1 - Ramp(_tuck, .612f, .861f));
                Centre += new Vector3(.039f, .049f, 0) * carry;
            }

            Spin = Quaternion.Slerp(Spin, angle, shift);
            Vector3 hold = Spin * socket;
            if (isCup == false)
            {
                Vector3 support = GetHoldAtHip();
                support += new Vector3(.012f, -.018f, -.003f) * (1 - Ramp(_tuck, .26f, .708f));
                hold = Vector3.Lerp(hold, support, loosen);
            }

            Vector3 finger = Centre + hold;
            if (_tuck > .778f)
            {
                finger.x = Mathf.Min(finger.x, -.286f);
            }

            var grip = new WristPose(Right.Drawing, finger, Right.Angle, Right.Radius);
            if (_tuck > .167f && Right.Drawing == GripDrawing.Cradle)
            {
                grip = new WristPose(GripDrawing.Fist, finger, Right.Angle, Right.Radius);
            }

            Right = GetPocketGrip(grip, -1, _tuck);
            var open = new WristPose(GripDrawing.Loose, new Vector3(.089f, -.101f, -.153f), 12, .02f);
            Left = Left.MoveTo(open, Ramp(_tuck, .026f, .643f));
            _attention *= 1 - _tuck * .76f;
        }
    }
}
