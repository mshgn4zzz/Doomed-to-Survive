using UnityEngine;

namespace Landing.World
{
    public partial class MilaGestures
    {
        private void ShowHands(float time)
        {
            float tremble = Mathf.Sin(38.1f * time) * .006f + Mathf.Cos(27.36f * time) * .012f;
            float show = Ramp(time, .044f, .488f) * (1 - Ramp(time, 2.427f, 3.56f));
            float stop = Ramp(time, 1.77f, 2.382f);
            var grip = new HandGesture(new Vector3(.116f, -.242f, .266f),
                new Vector3(-.861f, .239f, .481f), new Vector3(.56f, -.584f, .816f), FingerPose.Relaxed);
            var offered = new HandGesture(new Vector3(.071f, -.086f + tremble, .41f + .38f * tremble),
                new Vector3(-.181f, .486f + 6 * tremble, .556f), new Vector3(.5f, .18f, -.6f), FingerPose.Spread);
            _targetRight = grip.Blend(offered, show);
            var reach = new HandGesture(new Vector3(-.03f, -.189f, .293f),
                new Vector3(.68f, .676f, .624f), new Vector3(.2f, .6f, -.31f), FingerPose.Relaxed);
            _targetLeft = _targetLeft.Blend(reach, stop * show);
        }

        private void FoldArms(float time)
        {
            float weight = Ramp(time, .07f, .521f);
            float cross = Ramp(time, .19f, .654f);
            float lift = Ramp(time, .624f, .868f) * (1 - Ramp(time, 1.061f, 1.523f));
            var right = new HandGesture(new Vector3(-.063f, -.207f, .128f),
                new Vector3(-1, .2f, -.41f), new Vector3(.4f, .1f, -.912f), FingerPose.Fist, .085f);
            var left = new HandGesture(new Vector3(.078f, -.134f + lift * .022f, .225f),
                new Vector3(.71f, .22f, -.873f), new Vector3(-.22f, 0, -.972f), FingerPose.Relaxed, .161f);
            var passing = new HandGesture(new Vector3(-.132f, -.121f, .309f), new Vector3(.782f, .244f, -.1f),
                new Vector3(-.09f, .32f, -.798f), FingerPose.Spread);
            _targetRight = _targetRight.Blend(right, weight);
            _targetLeft = _targetLeft.Blend(passing, Ramp(time, .027f, .298f)).Blend(left, cross);
        }

        private void WipeBrow(float time)
        {
            float rub = Ramp(time, .491f, 1.141f);
            float pass = Ramp(time, .068f, .574f) * (1 - Ramp(time, 1.667f, 2.379f));
            float puff = Mathf.Sin(time * 4.29f) * .029f;
            var up = new HandGesture(new Vector3(.159f - rub * .031f, .15f + puff, .152f),
                new Vector3(-.227f - .29f * rub, .95f, -.256f), new Vector3(-.57f, -.12f, -.8f),
                FingerPose.Relaxed, -.166f);
            var brow = new HandGesture(new Vector3(.215f, -.117f, .291f),
                new Vector3(.012f, 1, -.014f), new Vector3(-.875f, -.013f, -.536f), FingerPose.Relaxed);
            _targetRight = _targetRight.Blend(brow, pass).Blend(up, pass * pass);
            var side = new HandGesture(new Vector3(-.156f, -.321f, .154f),
                new Vector3(.912f, -.48f, -.273f), new Vector3(-.134f, .053f, -.816f), FingerPose.Relaxed);
            _targetLeft = _targetLeft.Blend(side, .843f);
        }

        private void HoldWrist(float time)
        {
            float grip = Ramp(time, .32f, .692f);
            float startle = Ramp(time, .82f, 1.115f) * (1 - Ramp(time, 1.654f, 2.058f));
            float quiet = Ramp(time, 3.5f, 5);
            var right = new HandGesture(new Vector3(.019f, -.22f + startle * .036f, .221f),
                new Vector3(-.64f, .637f, -.2f), new Vector3(-.619f, -.196f, -.57f), FingerPose.Fist);
            var left = new HandGesture(new Vector3(-.098f, -.285f + startle * .029f, .269f),
                new Vector3(.615f, .816f, -.379f), new Vector3(-.16f, -.183f, -.653f), FingerPose.Relaxed);
            _targetRight = _targetRight.Blend(right, 1 - quiet * .483f);
            _targetLeft = _targetLeft.Blend(left, grip * (1 - quiet));
        }

        private void Exhale(float time)
        {
            float ease = Ramp(time, 1.791f, 2.977f);
            float press = Ramp(time, .08f, .611f);
            var right = new HandGesture(new Vector3(.079f, -.145f - ease * .078f, .149f),
                new Vector3(-.475f, .872f, -.249f), new Vector3(-.2f, -.137f, -.84f), FingerPose.Spread);
            var left = new HandGesture(new Vector3(-.087f, -.209f, .191f),
                new Vector3(.649f, .701f, -.411f), new Vector3(-.071f, -.214f, -.742f), FingerPose.Relaxed);
            _targetRight = _targetRight.Blend(right, 1 - ease);
            _targetLeft = _targetLeft.Blend(left, press * (1 - Ramp(time, 1.221f, 2.074f)));
        }

        private void Shrug(float time)
        {
            float lift = Ramp(time, .142f, .576f) * (1 - Ramp(time, 1.27f, 1.989f));
            float arc = Mathf.Sin(time * 5.216f) * .041f;
            var ask = new HandGesture(new Vector3(-.232f, -.122f + arc, .262f), new Vector3(-.445f, .267f, .836f),
                new Vector3(.051f, .913f, -.43f), FingerPose.Spread);
            var hip = new HandGesture(new Vector3(.199f, -.281f, .099f), new Vector3(-.79f, -.22f, -.355f),
                new Vector3(.14f, -.03f, -1), FingerPose.Relaxed, .541f);
            _targetLeft = _targetLeft.Blend(ask, lift);
            _targetRight = hip;
        }

        private void Indicate(float time)
        {
            float turn = Ramp(time, .164f, .774f) * (1 - Ramp(time, 1.952f, 2.88f));
            float arc = Ramp(time, .64f, 1.025f) * (1 - Ramp(time, 1.3f, 1.82f));
            var point = new HandGesture(new Vector3(.295f, -.051f + .054f * arc, .434f),
                new Vector3(.885f, .239f + .23f * arc, .443f), new Vector3(.1f, -.918f, -.373f),
                FingerPose.Pointing, -.348f);
            _targetRight = _targetRight.Blend(point, turn);
        }
    }
}
