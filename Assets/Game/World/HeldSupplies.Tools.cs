using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private void SwitchLamp(bool isLit)
        {
            float click = Beat(.226f, .492f, .521f, .711f);
            float focus = Ramp(.469f, .731f);
            var position = new Vector3(.041f + focus * .041f, -.054f + click * .009f, .395f + .052f * focus);
            var spin = Quaternion.Euler(10 - 22 * focus, -47 + 28 * focus, -13);
            Prop = Set("PocketTorch", position, spin);
            Quaternion grip = spin * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, -68, 0);
            Transform hand = Set("Cradle", Local(Prop, Vector3.back * .051f), grip, .86f);
            hand.localScale = new Vector3(-.84f, .86f, .86f);
            Grasp(hand, new Vector3(-.098f, -.043f, -.064f), false);
            float shift = .005f;

            if (isLit)
            {
                shift = .019f;
                Set("Indicator", position, spin);
            }

            Set("Switch", Local(Prop, new Vector3(0, .041f - .006f * click, shift)), spin);
            Vector3 finger = Local(Prop, new Vector3(-.01f, .046f + .043f * (1 - click), shift));
            Transform left = Set("Pinch", finger, Quaternion.Euler(-14, 14, -12 + click * 17), .84f);
            left.localScale = new Vector3(-.84f, .84f, .84f);
            Grasp(left, new Vector3(.119f, -.046f, -.067f), true);
        }

        private void ThrowCan()
        {
            float draw = Beat(.216f, .405f, .427f, .607f);
            float toss = Ramp(.433f, .617f);
            float fall = Ramp(.62f, .842f);
            var start = new Vector3(.058f, -.06f, .379f);
            var ready = new Vector3(.196f, -.097f, .315f);
            var end = new Vector3(.088f, -.06f, .461f);
            Vector3 position = Vector3.Lerp(Vector3.Lerp(start, ready, draw), end, toss);
            position.y += .035f * Mathf.Sin(Mathf.PI * toss);
            var tilt = Quaternion.Euler(-12 - 28 * draw + 31 * toss, -12 - 13 * toss, -9 - 18 * draw + 25 * toss);

            if (_phase < .61f)
            {
                Prop = Set("Rattle", position, tilt, 1.08f);
                Transform hand = Set("Cradle", Local(Prop, Vector3.down * .011f), tilt);
                hand.localScale = new Vector3(-.83f, .91f, .83f);
                Grasp(hand, new Vector3(-.098f, -.043f, -.064f), false);
                return;
            }

            float reach = Beat(.606f, .697f, .717f, .82f);
            position += new Vector3(.066f - .057f * reach + .041f * fall, -.033f - .089f * fall,
                -.041f + .146f * reach);
            Quaternion turn = Quaternion.Euler(4 + 19 * reach, -23, -35 - 16 * reach);
            Prop = Set("OpenPalm", position, turn, .92f);
            Prop.localScale = new Vector3(-.92f, .92f, .92f);
            Grasp(Prop, Vector3.zero, false);
        }

        private void SpreadRoll()
        {
            float toss = Ramp(.324f, .605f);
            float spread = Ramp(.429f, .784f);
            float pull = Beat(.178f, .378f, .526f, .683f);
            Vector3 start = new Vector3(-.016f, -.072f, .434f);
            Vector3 floor = new Vector3(.008f, -.189f, .815f);
            Vector3 center = Vector3.Lerp(start, floor, toss);
            center.y += .069f * Mathf.Sin(toss * Mathf.PI);
            Quaternion axis = Quaternion.Euler(-3 + spread * 317, -8 + 8 * toss, 6 - toss * 6);
            Prop = Set("SleepingRoll", center, axis, .81f - .28f * spread);

            if (_phase < .483f)
            {
                Vector3 straps = center + new Vector3(.019f * pull, -.009f, -.039f * pull);
                Set("RollStraps", straps, Quaternion.Euler(-3 - 10 * pull, -8, 6), .82f + .063f * pull);
            }

            if (spread > 0)
            {
                Vector3 edge = center - Vector3.up * .046f;
                Transform sheet = Set("BedSheet", edge, Quaternion.Euler(-6, 180, 0));
                sheet.localScale = new Vector3(.84f, 1, .61f * spread);
            }

            Vector3 support = center + new Vector3(-.119f, -.041f, -.017f);
            support += new Vector3(-.037f, .032f, -.196f) * spread;
            Transform left = Set("OpenPalm", support, Quaternion.Euler(-17 + toss * 31, 24, 132 - toss * 114));
            Grasp(left, Vector3.zero, true);
            Vector3 fingers = center + new Vector3(.086f + .059f * pull, 0, -.076f - .109f * spread);
            fingers += new Vector3(.072f, -.061f, -.16f) * spread;
            Pinch(fingers, Quaternion.Euler(21 * toss, 14, -4 - 22 * pull));
        }
    }
}
