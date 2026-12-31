using Landing.Application;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        public float Sling => Ramp(_tuck, .173f, .927f);

        private void InspectWeapon(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Pistol:
                case WeaponId.Carbine:
                case WeaponId.Pump:
                    CheckAction(id);
                    break;

                case WeaponId.Knife:
                    FollowEdge();
                    break;

                case WeaponId.Hatchet:
                    TurnHatchet();
                    break;

                case WeaponId.Pipe:
                    KeepTime();
                    break;
            }
        }

        private void CheckAction(WeaponId id)
        {
            float study = Beat(.106f, .236f, .272f, .342f);
            float brace = Beat(.27f, .347f, .447f, .512f);
            float sight = Beat(.501f, .649f, .741f, .839f);
            if (id == WeaponId.Pump)
            {
                sight = Beat(.492f, .65f, .728f, .854f);
            }

            float tap = Beat(.689f, .714f, .723f, .783f);
            float settle = Beat(.72f, .759f, .781f, .837f);
            float grin = Beat(.608f, .648f, .726f, .768f);
            float depth = Mathf.Clamp(-_eye.z - .717f, .079f, .234f);
            Vector3 magazine;
            Vector3 pull;
            Vector3 aim;
            Vector3 point;
            Quaternion look;
            float muzzle;
            float lift;

            if (IsPistol)
            {
                Mechanism = Beat(.346f, .412f, .424f, .45f);
                point = new Vector3(-.036f - .003f * study, .043f + .092f * study, -.247f);
                look = Quaternion.Euler(-26 - 18 * study + 21 * brace, 112 - 31 * study, -41 * study + 16 * brace);
                magazine = new Vector3(.033f, -.019f, .03f);
                pull = new Vector3(.004f, .115f, .068f - .049f * Mechanism);
                aim = new Vector3(-.038f, .158f, -.271f);
                muzzle = .104f;
                lift = 14.7f;
            }
            else if (IsCarbine)
            {
                Mechanism = Beat(.352f, .414f, .423f, .452f);
                point = new Vector3(-.078f - .009f * study, -.021f + .041f * study + .05f * brace, -.243f);
                look = Quaternion.Euler(-15 + 12 * study, 92 + 7 * study, -17 * study - 47 * brace);
                magazine = new Vector3(.002f, .051f, .246f);
                pull = new Vector3(-.056f, .078f, .154f - .093f * Mechanism);
                aim = new Vector3(-.078f, .121f, -depth);
                muzzle = .139f;
                lift = 7.3f;
            }
            else
            {
                Mechanism = Beat(.315f, .396f, .418f, .481f);
                float draw = Step(.715f, .812f);
                point = new Vector3(-.093f - .017f * draw, -.016f - .021f * study + .036f * draw, -.24f);
                look = Quaternion.Euler(7 - 29 * study - 18 * brace, 82 + 17 * study, 38 * study - 13 * brace);
                magazine = new Vector3(.006f, .039f, .258f);
                pull = new Vector3(0, .049f, .267f - .128f * Mechanism);
                aim = new Vector3(-.074f, .123f, -depth);
                muzzle = .116f;
                lift = 11.6f;
            }

            point += new Vector3(.023f, -.011f, .028f) * Mechanism;
            point = Vector3.Lerp(point, aim, sight);
            point += new Vector3(-.014f, .017f, .054f) * tap;
            Quaternion target = Quaternion.LookRotation(_eye - point - Vector3.up * muzzle, Vector3.up);
            target *= Quaternion.Euler(-lift * tap + 2.4f * settle, -4 * tap, -5 - 8 * tap);
            Place(point, Quaternion.Slerp(look, target, sight));

            float distance = .078f;
            float clear = .069f;
            switch (id)
            {
                case WeaponId.Pistol:
                    clear += .056f * brace;
                    break;

                case WeaponId.Carbine:
                    distance += .089f * brace + .035f * study;
                    clear += .107f * brace + .102f * Beat(.233f, .267f, .296f, .343f);
                    break;

                case WeaponId.Pump:
                    distance += .052f * Beat(.139f, .293f, .451f, .57f);
                    break;
            }

            Right = HoldGrip(sight, distance);
            if (IsPistol == false)
            {
                magazine.z -= .052f * (1 - _pull);
            }

            float support = 0;
            if (IsPistol == false)
            {
                support = .286f * (1 - sight);
            }

            Left = new WristPose(GripDrawing.Cradle, At(magazine.x, magazine.y, magazine.z),
                51 - 7 * sight, .059f, support);
            float hand = Beat(.224f, .331f, .456f, .513f);
            if (id == WeaponId.Pump)
            {
                hand = Beat(.117f, .261f, .491f, .547f);
            }

            Vector3 socket = At(pull.x, pull.y, pull.z);
            socket.y += .029f * Mathf.Sin(hand * Mathf.PI);
            var grip = new WristPose(GripDrawing.Fist, socket, 39 + 15 * brace, clear);
            Left = Left.MoveTo(grip, hand);
            if (IsPistol)
            {
                var proud = new WristPose(GripDrawing.Brush, new Vector3(.061f, .068f, -.145f), 38, .012f);
                Left = Left.MoveTo(proud, Beat(.459f, .566f, .762f, .88f));
            }

            _tilt = -.107f * study + .097f * sight - .056f * tap;
            _lift += .006f * study - .011f * sight + .008f * tap;
            _attention *= 1 - sight;
            _wag += .14f * grin;
            _perk += .66f * grin - .39f * tap;
            Spread = .36f + .58f * brace;
            IsBlinking = _time > .426f && _time < .449f;
            if (grin > .23f)
            {
                Feeling = Mood.Amused;
                _wink = Beat(.616f, .642f, .712f, .731f);
                _mouth = 4;
                _strength = grin;
            }
            else
            {
                Smile(Beat(.739f, .784f, .862f, .943f));
            }
        }

        private WristPose HoldGrip(float sight, float distance)
        {
            Vector3 palm = At(0, .006f, -.002f);
            Vector3 sightLine = palm - _eye;
            Vector3 barrel = Spin * Vector3.forward;
            Vector3 axis = barrel - sightLine * (barrel.z / Mathf.Max(.066f, sightLine.z));
            float pitch = Mathf.Atan2(axis.y, Mathf.Max(.06f, axis.x)) * Mathf.Rad2Deg;
            float face = Ramp(sight, .24f, .907f);
            float angle = Mathf.Lerp(Mathf.Clamp(pitch + 6, -24, 67), 53, face);
            var grip = GripDrawing.Trigger;
            if (face > .631f)
            {
                grip = GripDrawing.Fist;
            }

            return new WristPose(grip, palm, angle, distance, 1 - face);
        }

        private void SlingWeapon()
        {
            float swing = Ramp(_tuck, 0, .53f);
            float loop = Ramp(_tuck, .598f, 1);
            float pass = Ramp(_tuck, .654f, .941f);
            float shift = Ramp(_tuck, .403f, 1);
            var anchor = new Vector3(-.021f, -.194f, .448f);
            var axis = new Vector3(-.035f, -.995f, .092f);
            Quaternion pocket = Quaternion.LookRotation(axis, Vector3.forward);
            if (IsCarbine)
            {
                anchor = _storage.position;
                pocket = _storage.rotation;
            }

            Quaternion side = Quaternion.LookRotation(new Vector3(.124f, -.956f, -.156f),
                new Vector3(.736f, 0, .678f));
            Spin = Quaternion.Slerp(Spin, side, swing);
            Spin = Quaternion.Slerp(Spin, pocket, shift);
            Vector3 path = Vector3.Lerp(Centre, new Vector3(-.39f, -.159f, -.177f), swing);
            path.x = Mathf.Lerp(path.x, anchor.x, Ramp(_tuck, .718f, .971f));
            path.y -= .081f * Mathf.Sin(Mathf.PI * swing);
            path.y = Mathf.Lerp(path.y, anchor.y, loop);
            path.z = Mathf.Lerp(path.z, anchor.z, Ramp(_tuck, .397f, .856f));
            if (IsCarbine)
            {
                float liftOver = Ramp(_tuck, .653f, .814f) * (1 - Ramp(_tuck, .862f, .968f));
                path.z += .041f * liftOver;
                path.y += .059f * liftOver;
            }

            Centre = path;

            float hold = .231f * Ramp(_tuck, .52f, .804f);
            var turn = new WristPose(GripDrawing.Fist, At(0, .016f, hold), -93, .143f);
            Right = Right.MoveTo(turn, Ramp(_tuck, 0, .124f));
            var lift = new WristPose(GripDrawing.Brush, new Vector3(-.163f, -.239f, -.108f), -72);
            Right = Right.MoveTo(lift, pass);
            var slide = new WristPose(GripDrawing.Brush, new Vector3(.102f, -.081f, -.134f), -18, .042f);
            var relax = new WristPose(GripDrawing.Loose, new Vector3(.187f, -.197f, -.098f), -73);
            Left = Left.MoveTo(slide, Ramp(_tuck, 0, .33f));
            Left = Left.MoveTo(relax, Ramp(_tuck, .266f, .767f));
            Spread = Mathf.Max(Spread, swing * (1 - shift));
            _attention *= 1 - loop;
        }

        private void FollowEdge()
        {
            _support = Step(.016f, .197f);
            float shine = Beat(.118f, .232f, .249f, .339f);
            float trace = Beat(.242f, .336f, .598f, .709f);
            float slide = Step(.344f, .582f);
            float watch = Beat(.54f, .64f, .746f, .866f);
            float nod = Beat(.718f, .758f, .767f, .821f);
            var point = new Vector3(-.046f + .032f * trace, .057f + .003f * trace + .014f * shine, -.241f);
            var angle = Quaternion.Euler(6 - 24 * shine, -39 * shine + 21 * trace, -6 - 34 * trace - 7 * shine);
            angle *= Quaternion.AngleAxis(-61 * trace - 22 * shine - 16 * watch, Vector3.up);
            Place(point, angle);
            Right = new WristPose(GripDrawing.Fist, At(0, 0, 0), 46, .06f);
            Vector3 tip = At(-.011f, .11f + .202f * slide, -.012f);
            tip += Vector3.up * (.048f * Mathf.Sin(trace * Mathf.PI));
            var stroke = new WristPose(GripDrawing.Trace, tip, 21 + 36 * slide, .039f, .32f);
            Left = new WristPose(GripDrawing.Loose, new Vector3(.042f, -.046f, -.102f), 36, .006f);
            Left = Left.MoveTo(stroke, trace);
            _tilt = -.048f + .138f * (slide - .51f) * trace + .082f * watch;
            _lift -= .01f * nod;
            _perk += .44f * watch;
            _attention *= 1 - .9f * watch;
            Smile(Beat(.626f, .681f, .782f, .864f));
        }

        private void TurnHatchet()
        {
            float rotate = Beat(.141f, .318f, .466f, .615f);
            float thumb = Beat(.177f, .324f, .518f, .673f);
            float heave = Beat(.529f, .673f, .692f, .757f);
            float drop = Beat(.672f, .744f, .759f, .828f);
            float polish = Mathf.Sin(44 * _time) * thumb;
            var point = new Vector3(-.069f + .036f * heave,
                -.037f - .048f * rotate + .062f * heave - .058f * drop, -.277f);
            var angle = Quaternion.Euler(-13 + rotate * 27, -63 * rotate, -33 - rotate * 16 - 16 * heave);
            Place(point, angle);
            Right = new WristPose(GripDrawing.Fist, At(0, .031f, 0), 26 + 19 * heave, .031f);
            Left = new WristPose(GripDrawing.Cradle, At(0, .174f, -.009f), 46, .104f);
            var rub = new WristPose(GripDrawing.Brush, At(.004f, .142f + .045f * polish, -.024f), 38, .027f);
            Left = Left.MoveTo(rub, thumb);
            _tilt += .13f * rotate - .059f * heave;
            _lift += .011f * heave - .012f * drop;
            _attention *= 1 - heave;
            Widen(.89f * drop);
        }

        private void KeepTime()
        {
            float sweep = Beat(.192f, .304f, .642f, .785f);
            float first = Beat(.279f, .419f, .427f, .513f);
            float second = Beat(.492f, .61f, .624f, .712f);
            float tap = first + second;
            float tempo = Mathf.Sin(28.7f * (_time - .163f));
            Vector3 point = new Vector3(-.078f + .041f * tempo * sweep, -.059f - .049f * tap, -.254f);
            Quaternion spin = Quaternion.Euler(-4, 17 + 27 * tempo * sweep, -39 - 46 * tap + (6 - 6 * tempo) * sweep);
            Place(point, spin);
            Right = new WristPose(GripDrawing.Fist, At(0, .064f, 0), 36 - 14 * tap, .04f);
            Left = new WristPose(GripDrawing.Cradle, At(0, .225f, 0), 37, .067f);
            var drum = new WristPose(GripDrawing.Spread, new Vector3(.081f, -.018f - .006f * tap, -.211f), 23);
            Left = Left.MoveTo(drum, sweep);
            _tilt = .125f * tempo * sweep;
            _lift -= .012f * tap;
            _wag += .168f * sweep;
            IsBlinking = second > .88f;
            Smile(sweep);
        }
    }
}
