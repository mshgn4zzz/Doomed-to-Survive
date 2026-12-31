using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ParcelAct
    {
        private void Toss(Item item)
        {
            _support = Step(.091f, .347f);
            float release = .412f;
            float dip = Beat(.193f, .313f, .334f, release);
            float launch = Beat(.328f, .432f, .446f, .572f);
            float catchUp = Beat(.44f, .622f, .632f, .724f);
            float load = Beat(.625f, .711f, .714f, .807f);
            float height = .224f;
            float width = .054f;

            if (item == Item.Scrap)
            {
                height = .121f;
                width = .049f;
                load *= 1.362f;
                release = .454f;
                dip = Beat(.261f, .394f, .416f, .456f);
                launch = Beat(.387f, .455f, .462f, .566f);
            }

            float flight = Mathf.InverseLerp(release, .632f, _time);
            float across = Step(release, .622f);
            Quaternion spin;
            if (item == Item.Scrap)
            {
                spin = Quaternion.Euler(22 + 194 * flight, -43 + 77 * flight, -9 - 180 * flight);
            }
            else
            {
                float roll = 26 - 31 * flight + 19 * load - 11 * launch;
                spin = Quaternion.Euler(-51 - 365 * flight, -6 + 13 * flight, roll);
                spin *= Quaternion.AngleAxis(189 * flight, Vector3.up);
            }

            float arc = 4 * flight * (1 - flight);
            var start = new Vector3(-width, .037f - .082f * dip + .052f * launch, -.262f);
            var end = new Vector3(width - .022f * load, .051f + .047f * catchUp - .044f * load, -.247f);
            Vector3 point = start;
            if (flight >= 1)
            {
                point = end;
            }
            else if (flight > 0)
            {
                point = Vector3.Lerp(new Vector3(-width, .087f, -.262f), new Vector3(width, .093f, -.247f), flight);
            }

            point += new Vector3(-.017f, height, -.033f) * arc;
            Place(point, spin);

            Vector3 source = Vector3.Lerp(Centre, start, across);
            Vector3 target = Vector3.Lerp(end, Centre, Step(.632f, .686f));
            var open = new WristPose(GripDrawing.Spread, start + new Vector3(.027f, -.036f, 0), 16 + 47 * launch);
            Right = new WristPose(GripDrawing.Cradle, source + new Vector3(-.007f, -.019f, 0), 27, .053f);
            Right = Right.MoveTo(open, Ramp(flight, 0, .141f) * (1 - Step(.667f, .815f)));
            var catchPoint = target + new Vector3(.01f, -.03f, 0);
            var catchHand = new WristPose(GripDrawing.Cradle, catchPoint, 20, .052f, .238f);
            var wait = new WristPose(GripDrawing.Spread, end + new Vector3(.002f, -.043f, .03f), 21 + 11 * catchUp);
            Left = Left.MoveTo(wait.MoveTo(catchHand, Step(.572f, .626f)), _pull);
            var close = target + new Vector3(.003f, -.023f, -.014f);
            var clasp = new WristPose(GripDrawing.Pinch, close, 25, .063f, .136f);
            Left = Left.MoveTo(clasp, Beat(.622f, .662f, .723f, .79f));

            float collect = Step(.687f, .818f);
            Vector3 belt = new Vector3(-.035f, -.018f, -.209f);
            Centre = Vector3.Lerp(Centre, belt, collect);
            Right = Right.MoveTo(new WristPose(GripDrawing.Fist, belt, 38, .062f), collect);
            Left = Left.MoveTo(new WristPose(GripDrawing.Loose, belt + Vector3.right * .059f, 46, .06f), collect);
            _tilt = -.112f * (1 - across) + .069f * across;
            _lift += .014f * arc - .01f * load;
            _perk += .861f * arc;
            _wag += .14f * launch;
            if (item == Item.Scrap)
            {
                Widen(.592f * load);
            }
            else
            {
                Smile(Beat(.46f, .61f, .716f, .803f));
            }
        }

        private void OpenKit()
        {
            float open = Beat(.176f, .316f, .478f, .622f);
            float check = Beat(.292f, .363f, .418f, .493f);
            float shut = Beat(.521f, .618f, .629f, .686f);
            float nod = Beat(.604f, .681f, .707f, .806f);
            var point = new Vector3(-.022f, .049f + open * .03f - .027f * shut, -.235f);
            Place(point, Quaternion.Euler(-14 + 31 * open, -15 + 21 * check, 3 * check));
            Mechanism = open;
            Right = new WristPose(GripDrawing.Cradle, At(-.049f, -.026f, -.01f), 17, .062f);
            Vector3 tip = new Vector3(.054f, .014f, .052f);
            tip += Quaternion.Euler(105 * open, 0, 0) * new Vector3(0, .009f, -.096f);
            var handle = new WristPose(GripDrawing.Pinch, At(tip.x, tip.y, tip.z), 45, .013f + .115f * open);
            var inside = new WristPose(GripDrawing.Trace, At(.018f, .023f, -.01f), 27, .062f);
            Left = handle.MoveTo(inside, check);
            _lift -= .01f * check + .009f * nod;
            _tilt += .109f * open;
            _attention *= 1 - nod;
            Smile(nod);
        }

        private void UnrollBandage()
        {
            _support = Step(.008f, .206f);
            float open = Beat(.232f, .483f, .552f, .736f);
            float check = Beat(.412f, .472f, .492f, .626f);
            float flip = Beat(.083f, .217f, .587f, .817f);
            float reach = Beat(.085f, .227f, .732f, .831f);
            float dip = .013f * Mathf.Sin(open * Mathf.PI);
            var point = new Vector3(-.028f - .061f * open, .027f + .022f * flip - .012f * open, -.219f);
            Quaternion angle = Quaternion.Euler(4 - 15 * check, 17 - 21 * flip, 18 + 64 * flip - 12 * check);
            Place(point, angle);
            Mechanism = open;
            if (open > 0)
            {
                Spin *= Quaternion.AngleAxis(-301 * open, Vector3.right);
            }

            var pinch = new Vector3(.016f + .192f * open, .02f * flip - .012f * open - dip, -.024f);
            Vector3 end = Centre + pinch;
            Right = new WristPose(GripDrawing.Cradle, Centre + new Vector3(-.021f, -.018f, -.01f), 37, .034f);
            Left = Left.MoveTo(new WristPose(GripDrawing.Pinch, end, 29 + 16 * check, .01f), reach);
            _tilt += .105f * check - .043f * flip;
            _lift += .006f * open - .013f * check;
            _perk += .31f * open;
            Smile(Beat(.527f, .652f, .743f, .827f));
        }

        private void TestBuckle()
        {
            float roll = Beat(.103f, .274f, .567f, .72f);
            float tug = Beat(.295f, .415f, .487f, .527f);
            float settle = Beat(.504f, .542f, .559f, .641f);
            var point = new Vector3(-.022f - .028f * tug + .024f * settle, .03f + .062f * roll, -.188f);
            Place(point, Quaternion.Euler(21, 64 - 97 * roll, 91 * roll - 31 * tug + 24 * settle));
            Right = new WristPose(GripDrawing.Fist, Centre + new Vector3(-.018f, -.008f, -.014f), 39);
            Mechanism = Beat(.172f, .293f, .563f, .64f);
            Vector3 tab = Centre + new Vector3(.026f + .077f * tug, .017f + .014f * settle, -.035f);
            Left = new WristPose(GripDrawing.Pinch, tab, 38, .013f);
            _tilt -= .11f * roll;
            _perk += .32f * settle;
            _wink = settle;
            Smile(Beat(.548f, .625f, .705f, .848f));
        }

        private void ReadBlister()
        {
            float read = Beat(.135f, .344f, .635f, .779f);
            float search = Step(.319f, .578f);
            float turn = Beat(.42f, .518f, .594f, .685f);
            var point = new Vector3(-.032f + .061f * search, .061f + .13f * read, -.186f - .04f * turn);
            Place(point, Quaternion.Euler(-44 - 27 * read + 144 * turn, 15, 13 - read * 28));
            Right = new WristPose(GripDrawing.Pinch, At(-.032f, 0, -.024f), 61, .016f);
            Left = new WristPose(GripDrawing.Pinch, At(.031f, 0, -.023f), 48, .016f);
            _tilt += .184f * read * (.8f - search);
            _lift -= .013f * read;
            _wink = Beat(.384f, .471f, .528f, .561f);
            Feeling = Mood.Worried;
        }

        private void CountCartridges(Item item)
        {
            float study = Beat(.116f, .273f, .632f, .762f);
            float roll = Beat(.264f, .411f, .464f, .603f);
            float count = Step(.227f, .637f);
            float tap = Mathf.Abs(Mathf.Sin(count * 3 * Mathf.PI));
            var point = new Vector3(-.037f, .033f + .051f * study, -.251f);
            var turn = Quaternion.Euler(-14 - 28 * study, 37 - 44 * roll, 4 - 12 * roll);

            if (item == Item.PistolRounds)
            {
                point += new Vector3(-.086f, -.13f, .079f) * roll;
                turn = Quaternion.Euler(-15, 24 + 36 * roll, 45 * roll);
            }

            if (item == Item.Shells)
            {
                point += new Vector3(.027f * Mathf.Cos(_time * 58), .1f, 0) * roll;
                turn = Quaternion.Euler(-11, 12, 21 * Mathf.Sin(_time * 54) * roll);
                _perk -= .69f * roll;
                Feeling = Mood.Worried;
            }

            Place(point, turn);
            Right = new WristPose(GripDrawing.Cradle, At(-.024f, -.023f, 0), 23, .062f);
            Left = new WristPose(GripDrawing.Pinch, At(.044f, .009f, -.01f), 23, .054f);
            if (item == Item.RifleRounds)
            {
                Vector3 edge = At(-.039f + .077f * count, .029f + .018f * tap, -.017f);
                Left = Left.MoveTo(new WristPose(GripDrawing.Trace, edge, 31, .063f), study);
                _lift -= .0037f * tap;
            }
            else if (item == Item.Shells)
            {
                var hush = new WristPose(GripDrawing.Trace, new Vector3(0, .29f, -.119f), 79, .012f);
                Left = Left.MoveTo(hush, Beat(.496f, .604f, .667f, .852f));
                _attention *= 1 - Step(.486f, .629f);
            }
            else
            {
                var pointDown = new WristPose(GripDrawing.Trace, new Vector3(-.113f, -.029f, -.22f), 7, .01f);
                Left = Left.MoveTo(pointDown, roll);
                Smile(Beat(.52f, .639f, .733f, .808f));
            }

            _tilt += .119f * roll;
        }

        private void ShakeCan()
        {
            _support = Step(.312f, .535f);
            float rattle = Beat(.138f, .279f, .426f, .499f);
            float listen = Beat(.437f, .537f, .642f, .76f);
            float shake = Mathf.Sin(54 * _time) * rattle;
            var point = new Vector3(-.064f - .048f * rattle + .029f * listen,
                .077f + .145f * rattle + .04f * shake, -.214f);
            Place(point, Quaternion.Euler(-12 + 38 * shake, 36 + 13 * shake, -29 * rattle));
            Right = new WristPose(GripDrawing.Fist, At(0, -.027f, -.014f), 52, .042f);
            var palm = new WristPose(GripDrawing.Brush, At(.019f, .047f, -.019f), 34, .042f);
            Left = Left.MoveTo(palm, Step(.437f, .556f));
            _tilt -= .139f * rattle;
            _lift += .008f * shake;
            Widen(.8f * listen);
        }

        private void CheckFilter()
        {
            float up = Beat(.176f, .347f, .47f, .697f);
            float show = Beat(.316f, .445f, .572f, .704f);
            float dust = Beat(.425f, .563f, .608f, .742f);
            Vector3 point = new Vector3(-.062f + .097f * show, .034f + .141f * up, -.237f);
            Place(point, Quaternion.Euler(-6 - 93 * show, 33 + 187 * up, -21 * dust));
            Vector3 basePoint = Centre + new Vector3(-.037f, -.053f + .027f * show, -.023f);
            Vector3 cover = Centre + new Vector3(.044f, .03f + .014f * show, -.024f);
            Right = new WristPose(GripDrawing.Cradle, basePoint, 26 + 18 * show, .08f);
            Left = new WristPose(GripDrawing.Brush, cover, 38 + 34 * show, .097f);
            Vector3 mesh = Centre + new Vector3(.022f, .023f, -.067f);
            var tap = new WristPose(GripDrawing.Trace, mesh, 39, .055f);
            Left = Left.MoveTo(tap, dust);
            _tilt += .126f * up;
            _lift += .008f * dust;
            IsBlinking = dust > .89f;
        }

        private void SwitchOn()
        {
            _support = Step(.04f, .274f);
            float raise = Beat(.087f, .264f, .713f, .793f);
            float turn = Beat(.166f, .375f, .463f, .638f);
            float wave = Beat(.43f, .537f, .717f, .807f);
            float pass = Step(.539f, .679f);
            float belt = Step(.681f, .809f);
            var point = new Vector3(-.049f + .031f * belt, .036f + .074f * raise, -.237f + .07f * belt);
            Vector3 palm = new Vector3(.096f + .038f * pass, .194f + .036f * pass, -.11f);
            Quaternion study = Quaternion.Euler(12 - 38 * turn, 85 - 52 * turn, -9 * turn);
            Quaternion test = Quaternion.LookRotation(palm - point, Vector3.up);
            Place(point, Quaternion.Slerp(study, test, wave));
            Mechanism = Beat(.485f, .514f, .684f, .713f);
            Right = new WristPose(GripDrawing.Fist, At(0, 0, -.031f), 46 - 41 * belt, .089f);
            var press = new WristPose(GripDrawing.Trace, At(0, .046f, .021f), 32, .014f);
            Left = Left.MoveTo(press, Beat(.17f, .359f, .485f, .59f));
            var check = new WristPose(GripDrawing.Spread, palm, 74 + 11 * pass, .017f);
            Left = Left.MoveTo(check, Step(.487f, .568f));
            var relax = new WristPose(GripDrawing.Loose, new Vector3(.047f, .039f, -.163f), 31);
            Left = Left.MoveTo(relax, Step(.706f, .845f));
            _wink = Beat(.492f, .537f, .643f, .699f);
            _tilt += .146f * turn - .089f * wave;
            _attention *= 1 - wave;
            _lift += .009f * pass;
            Smile(Beat(.634f, .7f, .757f, .826f));
        }
    }
}
