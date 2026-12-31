using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        private Vector3 _lip;
        public Pose Lid { get; private set; }
        public Pose Spoon { get; private set; }
        public bool IsScooping { get; private set; }
        public bool IsLoaded { get; private set; }
        public float MealSeconds { get; private set; }

        public bool CanFinish(ItemUse use)
        {
            return use.IsReceived && _gift != null && _gift.IsAccepted && _gift.IsFromMila == false &&
                _gift.IsInventory == false && _gift.Item == use.Item;
        }

        public void TakeBite(ItemUse use, Vector3 viewer, Vector3 mouth)
        {
            _eye = viewer;
            ResetPose();
            SetContact();
            InspectSupply(use.Item);

            _time = use.Phase;
            MealSeconds = _gift.Elapsed + use.Elapsed;
            float sip = Beat(.341f, .572f, .682f, .812f);
            if (use.Item == Item.SweetDrink)
            {
                sip = Beat(.341f, .572f, .671f, .813f);
            }

            float gulp = Beat(.583f, .623f, .657f, .705f);
            float ready = Step(0, .241f);
            _tilt = Mathf.Lerp(_tilt, -.072f + .122f * sip, ready);
            _lift = -.007f + .014f * sip - .006f * gulp;
            _attention = 1 - .86f * sip;
            _perk += .32f * gulp;
            _wag += .075f * Step(.559f, .757f);
            IsBlinking = _time > .588f && _time < .697f;
            _lip = Vector3.MoveTowards(mouth + Vector3.up * (_lift - .004f), _eye, .076f);
            _tuck = Mathf.InverseLerp(.77f, .969f, _time);
            if (use.Item == Item.SweetDrink)
            {
                _tuck = Mathf.InverseLerp(.731f, .978f, _time);
            }

            _rest = Step(.946f, 1);
            IsStowed = _tuck >= .995f;
            IsPresent = IsStowed == false;
            IsScooping = false;
            IsLoaded = false;

            if (use.Item == Item.Stew || use.Item == Item.Broth)
            {
                EatSpoonful(use.Item == Item.Stew, sip, ready);
            }
            else
            {
                TakeSip(use.Item, sip, gulp, ready);
            }

            Settle();
            if (use.Item == Item.Water)
            {
                Uncap();
            }

            if (_time > .703f)
            {
                Smile(Beat(.703f, .781f, .874f, .982f));
            }

            React();
        }

        private void TakeSip(Item meal, float sip, float gulp, float ready)
        {
            bool isBottle = meal == Item.Water;
            bool isMilk = meal == Item.Milk;
            var grip = new Vector3(-.051f, .061f, -.209f);
            if (meal == Item.SweetDrink)
            {
                grip.x += .083f * Beat(.671f, .764f, .788f, .936f);
            }

            var edge = new Vector3(0, .051f, .052f);
            Quaternion rest = Quaternion.Euler(4, -18, 3);
            float angle = 52;
            if (isBottle)
            {
                grip.y = .028f;
                angle = 73;
                edge = Vector3.up * .136f;
                rest = Quaternion.Euler(-5, 5, 4);
            }
            else if (isMilk)
            {
                angle = 62;
                edge = new Vector3(0, .054f, .0365f);
                rest = Quaternion.Euler(5, 0, 4);
            }

            Quaternion baseSpin = Quaternion.Slerp(Spin, rest, ready);
            float yaw = 6;
            if (isBottle)
            {
                yaw = 33;
            }

            Quaternion tip = Quaternion.Euler(angle + 7 * gulp, yaw, 4);
            Vector3 rim = Vector3.Lerp(Centre, grip, ready) + baseSpin * edge;
            Spin = Quaternion.Slerp(baseSpin, tip, sip);
            Centre = Vector3.Lerp(rim, _lip, sip) - Spin * edge;
            Centre -= Vector3.forward * (.023f * Mathf.Sin(Mathf.PI * sip));
            Vector3 hold = At(-.019f, -.039f, -.023f);
            var primary = new WristPose(GripDrawing.Cradle, hold, 39 + 22 * sip, .051f);
            var other = new WristPose(GripDrawing.Brush, At(.029f, -.007f, -.024f), 44 + 17 * sip, .033f);
            if (isBottle)
            {
                primary = new WristPose(GripDrawing.Fist, At(-.013f, -.047f, -.003f), 53 + 13 * sip, .057f);
            }
            else if (isMilk == false)
            {
                primary = new WristPose(GripDrawing.Pinch, At(-.069f, .004f, -.009f), 47 + 12 * sip, .025f);
                other = new WristPose(GripDrawing.Cradle, At(.023f, -.039f, -.012f), 34 + 25 * sip, .05f);
            }

            Right = Right.MoveTo(primary, ready);
            Left = Left.MoveTo(other, ready);
        }

        private void Uncap()
        {
            float turn = Beat(.088f, .176f, .785f, .825f);
            float rise = Beat(.157f, .22f, .765f, .811f);
            float away = Beat(.214f, .342f, .675f, .771f);
            Vector3 point = At(0, .1262f + .036f * rise, 0);
            point = Vector3.Lerp(point, new Vector3(.065f, .013f, -.164f), away);
            Quaternion spin = Spin * Quaternion.Euler(0, 117 * turn, 0);
            spin = Quaternion.Slerp(spin, Quaternion.Euler(-6, 116, 37), away);
            Lid = new Pose(Quaternion.Inverse(Spin) * (point - Centre), Quaternion.Inverse(Spin) * spin);
            var pinch = new WristPose(GripDrawing.Pinch, point, 67 - 28 * away - 23 * turn, .019f);
            Left = Left.MoveTo(pinch, Beat(0, .115f, .797f, .866f));
        }

        private void EatSpoonful(bool isStew, float sip, float ready)
        {
            float scoop = Beat(.283f, .389f, .409f, .506f);
            float taste = Beat(.394f, .577f, .691f, .82f);
            float down = Step(.681f, .829f);
            float take = Step(.143f, .267f);
            if (isStew == false)
            {
                take = Step(0, .212f);
            }

            var cup = new Vector3(-.063f + .012f * scoop, .068f + .028f * scoop - .013f * taste,
                -.221f + .043f * taste);
            Centre = Vector3.Lerp(Centre, cup, ready);
            Spin = Quaternion.Slerp(Spin, Quaternion.Euler(7 + 7 * scoop, -9, 3), ready);
            var grip = new WristPose(GripDrawing.Cradle, At(-.016f, -.047f, -.013f), 24, .056f);
            if (isStew)
            {
                float open = Step(.056f, .208f);
                Quaternion rotation = Quaternion.Euler(-132 * open, 0, 0);
                var hinge = new Vector3(0, .051f, -.042f);
                Lid = new Pose(hinge + rotation * Vector3.forward * .042f, rotation);
                var ring = new WristPose(GripDrawing.Pinch, Centre + Spin * Lid.position, 41, .011f);
                Left = Left.MoveTo(ring, Beat(.003f, .078f, .162f, .216f));
            }
            else
            {
                grip = new WristPose(GripDrawing.Pinch, At(-.067f, .003f, -.019f), 48, .026f);
            }

            Right = Right.MoveTo(grip, ready);
            float level = Step(.218f, .325f) * (1 - Step(.752f, .862f));
            Vector3 bowl = At(.039f - .043f * scoop, .111f - .071f * scoop, -.005f);
            bowl = Vector3.Lerp(bowl, _lip, taste);
            bowl.y += .038f * Mathf.Sin(taste * Mathf.PI);
            Quaternion spin = Quaternion.Euler(19 * scoop - 4, -78 + 27 * taste, 7);
            Vector3 handle = bowl - spin * Vector3.forward * .138f;
            var low = new Vector3(.102f, -.096f + .042f * down, -.159f);
            handle = Vector3.Lerp(low, handle, level);
            spin = Quaternion.Slerp(Quaternion.Euler(67, -29, 0), spin, level);
            Spoon = new Pose(handle + spin * Vector3.forward * .033f, spin);
            IsScooping = _time >= .216f && _time < .868f;
            IsLoaded = _time >= .388f && _time < .611f;
            var pinch = new WristPose(GripDrawing.Pinch, handle, 9 + 12 * level + 35 * taste, .014f);
            Left = Left.MoveTo(pinch, take * (1 - Step(.858f, .946f)));
            _mouth = 1;
            _strength = .783f * sip;
        }
    }
}
