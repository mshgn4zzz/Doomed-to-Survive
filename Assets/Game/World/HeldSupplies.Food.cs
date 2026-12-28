using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private void DrinkWater()
        {
            float turn = Ramp(.18f, .322f);
            float lift = Ramp(.263f, .403f);
            float away = Ramp(.329f, .471f);
            float tip = Beat(.372f, .59f, .692f, .847f);
            float swallow = Beat(.548f, .621f, .648f, .703f);
            var grip = new Vector3(-.072f, -.082f + .012f * turn, .468f);
            var lip = new Vector3(-.028f, -.076f, .126f);
            var rest = Quaternion.Euler(8, -14, -7 + 4 * turn);
            var tilt = Quaternion.Euler(-101 - 8 * swallow, -21, -11);
            Quaternion spin = Quaternion.Slerp(rest, tilt, tip);
            Vector3 neck = Vector3.Lerp(grip + rest * Vector3.up * .134f, lip, tip);
            neck += Vector3.up * (.038f * Mathf.Sin(tip * Mathf.PI) - .009f * swallow);
            Prop = Set("WaterBottle", neck - spin * Vector3.up * .134f, spin);
            Cradle(Prop, .93f);
            Vector3 cap = Local(Prop, Vector3.up * (.1262f + .041f * lift));
            var aside = new Vector3(.153f, -.090f + .022f * swallow, .373f);
            cap = Vector3.Lerp(cap, aside, away);
            Quaternion rotation = Quaternion.Euler(12 + 21 * away, -14 + turn * 104, -7 - 47 * away);
            Set("BottleCap", cap, rotation);
            var wrist = Quaternion.Euler(8 + 14 * away, -8 + 33 * turn, -5 - 17 * turn);
            Pinch(cap, wrist);
        }

        private void EatStew()
        {
            float scoop = Beat(.26f, .41f, .452f, .566f);
            float taste = Beat(.429f, .612f, .656f, .839f);
            var point = new Vector3(-.082f + scoop * .023f, -.061f - taste * .079f, .432f - taste * .059f);
            var angle = Quaternion.Euler(-17 - 7 * scoop, -8 - scoop * 7, 5 - scoop * 9);
            Prop = Set("StewTin", point, angle);
            Cradle(Prop);
            Vector3 hinge = Local(Prop, new Vector3(0, .051f, .042f));
            Quaternion lift = angle * Quaternion.Euler(51 + 82 * Ramp(.06f, .251f), 0, 0);
            Set("PullTop", hinge - lift * Vector3.forward * .042f, lift);
            EatSpoonful(scoop, taste, "StewBite");
        }

        private void EatBroth()
        {
            float scoop = Beat(.234f, .397f, .441f, .536f);
            float taste = Beat(.43f, .61f, .67f, .839f);
            var grip = new Vector3(-.092f + .022f * scoop, -.064f - .072f * taste, .439f - taste * .053f);
            var turn = Quaternion.Euler(-22 + 7 * taste, -11 + 12 * scoop, 5 - 8 * scoop);
            Prop = Set("BrothCup", grip, turn);
            SupportCup();
            EatSpoonful(scoop, taste, "SoupBite");
        }

        private void LiftCup()
        {
            float sip = Beat(.24f, .573f, .681f, .86f);
            float gulp = Beat(.536f, .611f, .632f, .724f);
            var rest = new Vector3(-.083f, -.072f, .447f);
            var rim = new Vector3(0, .051f, -.052f);
            var start = Quaternion.Euler(-18, -8, 6);
            var tip = Quaternion.Euler(-96 - gulp * 9, 8, 6);
            Quaternion spin = Quaternion.Slerp(start, tip, sip);
            var lip = new Vector3(-.025f, -.078f, .144f);
            Vector3 opening = Vector3.Lerp(rest + start * rim, lip, sip);
            opening.y += Mathf.Sin(sip * Mathf.PI) * .046f - .007f * gulp;
            Prop = Set("SweetCup", opening - spin * rim, spin);
            SupportCup();
            Vector3 fingers = Local(Prop, new Vector3(.048f, -.015f, -.021f));
            Hold(fingers, Quaternion.Euler(-12 * sip, -12, -32 - sip * 14));
        }

        private void SupportCup(float size = 1)
        {
            Vector3 socket = Local(Prop, new Vector3(-.034f, -.015f, .006f));
            Transform hand = Set("Cradle", socket, Prop.localRotation, 1.02f * size);
            Grasp(hand, new Vector3(-.098f, -.038f, -.057f), true);
        }

        private void EatSpoonful(float scoop, float taste, string bite)
        {
            Vector3 aim = new Vector3(.075f, .147f, -.017f);
            aim = Vector3.Lerp(aim, new Vector3(-.007f + .014f * scoop, .044f, -.006f), scoop);
            Vector3 bowl = Local(Prop, aim);
            var mouth = new Vector3(-.009f, -.065f, .099f);
            bowl = Vector3.Lerp(bowl, mouth, taste);
            bowl.y += .038f * Mathf.Sin(taste * Mathf.PI);
            Quaternion lift = Quaternion.Euler(19 * scoop - 9 - taste * 6, -62 - 65 * taste, -17 * taste);
            Vector3 point = bowl - lift * new Vector3(0, 0, .105f);
            Transform spoon = Set("DiningSpoon", point, lift);

            if (_phase >= .399f && _phase < .624f)
            {
                Set(bite, point, lift);
            }

            Vector3 fingers = Local(spoon, new Vector3(0, 0, -.021f));
            Hold(fingers, Quaternion.Euler(-6 + 8 * scoop, -23 - 13 * taste, 11 - 19 * taste));
        }

        private void SipMilk()
        {
            float tip = Beat(.288f, .581f, .687f, .857f);
            float swallow = Beat(.568f, .609f, .624f, .694f);
            var grip = new Vector3(-.078f, -.062f, .432f);
            var rest = Quaternion.Euler(-14, -13, -9);
            var tilt = Quaternion.Euler(-112 - swallow * 9, 21, 12);
            Quaternion spin = Quaternion.Slerp(rest, tilt, tip);
            var rim = new Vector3(0, .054f, -.0365f);
            var lip = new Vector3(-.032f, -.084f, .145f);
            Vector3 opening = Vector3.Lerp(grip + rest * rim, lip, tip);
            opening.y += Mathf.Sin(tip * Mathf.PI) * .039f - .006f * swallow;
            Prop = Set("MilkTin", opening - spin * rim, spin);
            Set("MilkTop", Local(Prop, Vector3.up * .051f), spin);
            Cradle(Prop);
            Vector3 fingers = Local(Prop, new Vector3(.041f, -.017f, -.014f));
            Hold(fingers, Quaternion.Euler(-16 * tip, -16, -24 - 17 * tip));
        }
    }
}
