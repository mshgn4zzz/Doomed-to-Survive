using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        private void InspectSupply(Item item)
        {
            switch (item)
            {
                case Item.Milk:
                case Item.Stew:
                    TurnTin(item == Item.Milk);
                    break;

                case Item.Broth:
                case Item.SweetDrink:
                    SmellCup(item == Item.SweetDrink);
                    break;

                case Item.Water:
                case Item.RawWater:
                    CheckWater(item == Item.RawWater);
                    break;

                case Item.Tape:
                case Item.Scrap:
                    Toss(item);
                    break;

                case Item.Bandage:
                    UnrollBandage();
                    break;

                case Item.Medkit:
                    OpenKit();
                    break;

                case Item.Dressing:
                    TestBuckle();
                    break;

                case Item.Tablets:
                    ReadBlister();
                    break;

                case Item.Bedroll:
                case Item.Cloth:
                    FeelFabric(item == Item.Bedroll);
                    break;

                case Item.PistolRounds:
                case Item.RifleRounds:
                case Item.Shells:
                    CountCartridges(item);
                    break;

                case Item.Rattle:
                    ShakeCan();
                    break;

                case Item.Filter:
                    CheckFilter();
                    break;

                case Item.Lamp:
                    SwitchOn();
                    break;
            }
        }

        private void Haul()
        {
            float load = GetLoad();
            bool isHot = _gift.GetAmount(Item.Broth) > 0 || _gift.GetAmount(Item.SweetDrink) > 0;
            float sink = Beat(0, .146f, .191f, .303f) * load;
            float surprise = Beat(.02f, .128f, .381f, .566f);
            float heft = Beat(.19f, .321f, .526f, .729f);
            float save = Beat(.325f, .438f, .461f, .591f);
            float brace = Beat(.47f, .607f, .769f, .91f);
            float glance = Beat(.449f, .582f, .793f, .897f);
            Sway = .79f * Mathf.Sin(_time * 31 + 1) * (heft + sink) * load;
            Mechanism = save;
            if (isHot)
            {
                Sway *= .27f;
                Mechanism = 0;
                sink *= .636f;
            }

            var point = new Vector3(.008f - .021f * save - .017f * brace,
                -.017f - .052f * sink + .031f * heft, -.257f + .005f * brace);
            Place(point, Quaternion.Euler(-10 + 7 * sink, 8 - 19 * brace, 4 * Sway - 11 * Mechanism));
            Right = new WristPose(GripDrawing.Brush, At(-.079f, .036f, -.098f), 18, .067f);
            Left = new WristPose(GripDrawing.Brush, At(.078f, .034f, -.102f), 21, .061f);
            float catchRim = 1 - Step(.025f, .294f);
            var first = new WristPose(GripDrawing.Pinch, At(-.121f, .084f, -.101f), 18, .066f);
            var second = new WristPose(GripDrawing.Pinch, At(.116f, .081f, -.102f), 18, .066f);
            Right = Right.MoveTo(first, catchRim);
            Left = Left.MoveTo(second, catchRim);
            var grab = new WristPose(GripDrawing.Spread, At(.117f, .139f, -.051f), 52, .064f);
            Left = Left.MoveTo(grab, save);
            var hug = new WristPose(GripDrawing.Brush, At(.078f, .005f, -.088f), 19, .03f);
            Left = Left.MoveTo(hug, brace);
            var steady = new WristPose(GripDrawing.Fist, At(-.07f, .131f, -.039f), 51, .063f);
            Right = Right.MoveTo(steady, .871f * brace);
            _tilt += .124f * surprise - .17f * save + .147f * glance;
            _lift += .011f * surprise - .013f * sink + .007f * glance;
            _attention *= 1 - glance;
            _wag += .144f * heft;
            IsBlinking = _time > .447f && _time < .481f;
            Spread = .85f;
            Widen(surprise);
            if (_time > .56f)
            {
                Feeling = Mood.Amused;
                Smile(Beat(.566f, .651f, .805f, .909f));
            }
        }

        private float GetLoad()
        {
            float count = 0;
            for (int i = 0; i < _gift.Kinds && count < 5; i++)
            {
                Item item = _gift.GetItem(i);
                float bulk = 1;
                if (item == Item.Scrap || item == Item.Bedroll)
                {
                    bulk = 2;
                }
                else if (item == Item.Bandage || item == Item.Tablets || item == Item.Cloth)
                {
                    bulk = .538f;
                }

                count += _gift.GetPackages(item) * bulk;
            }

            return Mathf.Lerp(.47f, 1, Mathf.InverseLerp(1, 5, count));
        }

        private void TurnTin(bool isMilk)
        {
            float show = Beat(.145f, .307f, .423f, .642f);
            float rub = Beat(.218f, .337f, .528f, .617f);
            float taste = Beat(.45f, .511f, .59f, .703f);
            float offer = Beat(.533f, .689f, .732f, .826f);
            float swipe = Mathf.Sin(48 * _time) * rub;
            float y = .018f + .127f * show;
            float roll = 15 * show;
            float turn = -69 + 162 * show;
            if (isMilk)
            {
                y += .053f * taste;
                roll = -21 * show + 17 * offer;
                turn = 11 + 276 * Step(.227f, .51f);
            }
            else
            {
                offer *= .27f;
            }

            var point = new Vector3(-.041f + .036f * offer, y, -.207f - .141f * offer);
            Place(point, Quaternion.Euler(9 - 34 * show, turn, roll));
            Right = new WristPose(GripDrawing.Cradle, Centre + new Vector3(-.023f, -.047f, -.003f), 29, .057f);
            Left = new WristPose(GripDrawing.Brush, Centre + new Vector3(.032f, .022f * swipe, -.026f), 32, .036f);
            var tap = new WristPose(GripDrawing.Trace, Centre + new Vector3(.017f, .059f, -.002f), 41, .02f);
            Left = Left.MoveTo(tap, Beat(.381f, .452f, .516f, .612f));
            _tilt -= .127f * show;
            _attention *= 1 - offer;
            if (isMilk)
            {
                Taste(taste, Mathf.Lerp(-5, 6, Step(.493f, .611f)));
                if (_time > .697f)
                {
                    Smile(Beat(.697f, .729f, .784f, .868f));
                    _wink = Beat(.694f, .711f, .753f, .79f);
                }
            }
            else
            {
                Smile(Beat(.468f, .58f, .693f, .78f));
                _perk += .56f * show;
            }
        }

        private void SmellCup(bool isSweet)
        {
            float raise = Beat(.124f, .399f, .581f, .756f);
            float scent = Beat(.341f, .461f, .519f, .59f);
            float puff = Beat(.536f, .596f, .627f, .683f);
            float sip = 0;
            if (isSweet)
            {
                sip = Beat(.412f, .534f, .575f, .649f);
            }

            var cup = new Vector3(-.023f + .043f * raise - .02f * sip, .027f + .176f * raise + .014f * scent,
                -.214f + .063f * raise);
            Place(cup, Quaternion.Euler(-3 + 9 * sip, -27 + 22 * raise, -2 + 5 * sip));
            Right = new WristPose(GripDrawing.Pinch, At(-.069f, .005f, -.016f), 51, .02f, .104f);
            Left = new WristPose(GripDrawing.Cradle, At(.03f, -.043f, -.005f), 42 + 19 * raise, .049f);
            _tilt = -.047f - .046f * raise;
            _lift -= .009f * scent;
            _attention *= 1 - .84f * Step(.551f, .769f);
            IsBlinking = scent > .597f;
            if (isSweet)
            {
                Taste(Beat(.543f, .612f, .654f, .748f), 4 - 9 * Step(.598f, .721f));
            }
            else
            {
                Widen(.89f * puff);
            }

            if (_time > .742f)
            {
                Smile(Beat(.742f, .781f, .818f, .903f));
            }
        }

        private void CheckWater(bool isDirty)
        {
            float raise = Beat(.11f, .319f, .544f, .719f);
            float test = Beat(.278f, .379f, .49f, .61f);
            float roll = 23.7f * Mathf.Sin(44 * _time) * test;
            float recoil = Beat(.446f, .535f, .617f, .739f);
            float back = 0;
            if (isDirty)
            {
                back = recoil;
                roll = -45 * test;
                Feeling = Mood.Worried;
                _tilt -= .18f * back;
                Widen(.907f * recoil);
            }
            else
            {
                Smile(recoil);
                _perk += .37f * raise;
            }

            var point = new Vector3(-.025f - .012f * raise - .008f * back, .032f + .159f * raise - .033f * back,
                -.211f - .085f * back);
            Place(point, Quaternion.Euler(-12 + test * 19, 62 * raise, 5 + roll + 21 * back));
            Right = new WristPose(GripDrawing.Fist, At(0, -.029f, -.013f), 65, .067f);
            Left = new WristPose(GripDrawing.Cradle, At(.016f, -.097f, 0), 23 + 15 * raise);
            var pointAt = new WristPose(GripDrawing.Trace, At(.038f, .031f, -.016f), 43, .018f);
            Left = Left.MoveTo(pointAt, test);
            var wave = new WristPose(GripDrawing.Spread, new Vector3(.103f, .155f, -.167f), 77);
            Left = Left.MoveTo(wave, back);
            _tilt += .106f * test;
            _lift += .014f * back;
        }

        private void FeelFabric(bool isBedroll)
        {
            float lift = Beat(.097f, .346f, .603f, .766f);
            float feel = Beat(.256f, .361f, .635f, .705f);
            float brush = Mathf.Sin(42 * _time) * feel;
            float settle = Beat(.497f, .622f, .686f, .817f);
            float y = .011f + .179f * lift;
            float across = -.023f - .007f * lift;
            float z = -.197f + .039f * lift;
            if (isBedroll)
            {
                y -= .172f * lift;
                Spread = .754f;
                Place(new Vector3(across + .033f * lift + .024f, y + .02f, z - .047f),
                    Quaternion.Euler(38 * lift, 15, -16 * lift));
                Right = new WristPose(GripDrawing.Cradle, At(-.089f, -.016f, -.077f), 32, .071f);
                Left = new WristPose(GripDrawing.Brush,
                    At(.081f - .025f * feel, .025f * brush, -.077f), 32, .068f);
            }
            else
            {
                Place(new Vector3(across + .019f * brush, y + .009f * brush, z),
                    Quaternion.Euler(-12 - 47 * lift, -6, -8 + 43 * lift));
                Right = new WristPose(GripDrawing.Pinch, At(-.036f, 0, -.035f), 63, .035f);
                Left = new WristPose(GripDrawing.Brush, At(.033f, .018f + .039f * brush, -.013f), 32, .055f);
            }

            _tilt -= .18f * lift;
            _lift -= .013f * settle;
            _attention *= 1 - .83f * feel;
            _perk -= .69f * settle;
            IsBlinking = feel > .79f;
            Smile(.844f * feel);
        }
    }
}
