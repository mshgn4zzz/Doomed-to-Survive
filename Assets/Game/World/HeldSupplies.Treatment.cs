using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private void TakeTablet()
        {
            float press = Beat(.204f, .379f, .428f, .536f);
            float drop = Ramp(.412f, .613f);
            float tip = Beat(.436f, .597f, .649f, .835f);
            var point = new Vector3(-.066f + .019f * press, -.062f - drop * .147f, .385f);
            var angle = Quaternion.Euler(-37 + press * 18, -15, 11 - press * 9);
            Prop = Set("Blister", point, angle, 1.18f);
            RestOnPalm(-.023f, -.028f, -.077f, .8f);
            Vector3 tablet = Local(Prop, new Vector3(.024f, .011f, .03f));
            tablet = Vector3.Lerp(tablet, new Vector3(.093f, -.013f, .36f), 1 - press);
            tablet = Vector3.Lerp(tablet, new Vector3(.016f, -.049f, .105f), tip);
            tablet.y += .018f * Mathf.Sin(tip * Mathf.PI);
            var rotation = Quaternion.Euler(-13 - 42 * tip, 9 + 12 * tip, -6);

            if (_phase >= .359f && _phase < .619f)
            {
                Set("Tablet", tablet + new Vector3(-.007f, .004f, 0), rotation, 1.16f);
            }

            Pinch(tablet, Quaternion.Euler(-15, 9 - 18 * press, 11 - tip * 22));
        }

        private void DressArm()
        {
            float reach = Ramp(.156f, .333f);
            float tie = Ramp(.622f, .76f);
            float release = Ramp(.731f, .845f);
            var elbow = new Vector3(-.361f, -.195f, .225f);
            var point = new Vector3(.018f + .024f * reach, -.082f + .024f * tie, .406f + .027f * reach);
            Quaternion direction = Quaternion.LookRotation(point - elbow);
            Transform hand = Set("OpenPalm", point, direction * Quaternion.Euler(14, 0, -26 + 18 * tie), .89f);
            Grasp(hand, Vector3.zero, true, elbow);

            if (_phase > .292f)
            {
                Vector3 start = point - direction * Vector3.forward * .007f;
                Transform gauze = Set("Wrap", start, direction, .88f);
                gauze.localScale = new Vector3(.88f, .88f, .29f + .71f * Ramp(.292f, .639f));
            }

            float revolution = Mathf.PI * 2 * Ramp(.294f, .672f);
            float around = .109f + .034f * Mathf.Sin(revolution);
            var offset = new Vector3(Mathf.Sin(revolution) * around, Mathf.Cos(revolution) * around,
                -.05f + .033f * tie);
            Vector3 during = point + direction * offset;
            Vector3 winding = Vector3.Lerp(new Vector3(.132f, .021f, .407f), during, reach);
            offset = new Vector3(.075f + .211f * release, .032f - .102f * release, -.021f);
            winding = Vector3.Lerp(winding, point + direction * offset, tie);
            Quaternion rotation = direction * Quaternion.Euler(0, 90, 0);
            string roll = "BandageRoll";

            if (Item == Item.Dressing)
            {
                roll = "DressingRoll";

                if (_phase > .612f)
                {
                    Transform lockPlate = Set("Fastener", point - direction * Vector3.forward * .007f, direction);
                    lockPlate.localScale = new Vector3(.9f, .9f, .49f + .41f * tie);
                }
            }

            Prop = Set(roll, winding, rotation);
            Vector3 fingers = Local(Prop, new Vector3(-.033f, .003f, 0));
            Pinch(fingers, Quaternion.Euler(6 - 24 * tie, -12, -9 + Mathf.Sin(revolution) * 17));

            if (_phase > .273f && _phase < .74f)
            {
                Vector3 anchor = point + direction * new Vector3(0, .051f, -.041f);
                Vector3 span = winding - anchor;

                if (span.sqrMagnitude > .0001f)
                {
                    Quaternion aim = Quaternion.LookRotation(span, direction * Vector3.forward);
                    Transform loose = Set("LooseBandage", anchor, aim * Quaternion.Euler(0, 0, 90));
                    loose.localScale = new Vector3(.9f, 1, span.magnitude);
                }
            }
        }

        private void OpenKit()
        {
            float release = Ramp(.194f, .393f);
            float take = Beat(.368f, .487f, .531f, .696f);
            float treat = Beat(.536f, .702f, .765f, .847f);
            var angle = Quaternion.Euler(-31 + release * 14, -9, -6 - take * 6);
            var point = new Vector3(-.067f - treat * .052f, -.069f - .039f * release, .454f - .056f * treat);
            Prop = Set("MedicineBox", point, angle, 1.21f);
            Quaternion open = angle * Quaternion.Euler(103 * release, 0, 0);
            Vector3 hinge = Local(Prop, new Vector3(0, .014f, .052f));
            Transform lid = Set("MedicineLid", hinge, open, 1.21f);
            RestOnPalm(-.047f, -.048f, -.064f, .95f);
            Vector3 vial = Local(Prop, new Vector3(.041f, .024f, .003f));
            Vector3 fingers = Local(lid, new Vector3(.048f, .028f, -.096f));
            fingers = Vector3.Lerp(fingers, vial, Ramp(.362f, .484f));
            fingers = Vector3.Lerp(fingers, new Vector3(.015f, -.067f, .294f), treat);
            fingers.y += .056f * Mathf.Sin(treat * Mathf.PI) - .008f * take;
            fingers.x += .048f * Mathf.Sin(treat * Mathf.PI);
            var tilt = Quaternion.Euler(-18, -14 * take - treat * 81, -6);
            Set("MedicineVial", Vector3.Lerp(vial, fingers, Ramp(.45f, .483f)), tilt);
            Pinch(fingers, Quaternion.Euler(-13 + take * 9, -13, 14 - 26 * treat));
        }

        private void RestOnPalm(float x, float y, float z, float size)
        {
            Vector3 start = Local(Prop, new Vector3(x, y, z));
            Quaternion spin = Prop.localRotation * Quaternion.Euler(0, 6, 179);
            Transform hand = Set("OpenPalm", start, spin, size);
            Grasp(hand, Vector3.zero, true);
        }

        private void GiveCare()
        {
            float help = Ramp(.18f, .517f);
            float work = Beat(.469f, .633f, .751f, .873f);
            Vector3 hand = Vector3.Lerp(new Vector3(-.169f, -.129f, .301f),
                new Vector3(-.108f, -.086f + .027f * work, .53f), help);
            Transform palm = Set("OpenPalm", hand, Quaternion.Euler(-16, 1, 21 + work * 12), .92f);
            Grasp(palm, Vector3.zero, true);
            var start = new Vector3(.092f, -.06f, .317f);
            var toward = new Vector3(.031f, .004f + .028f * work, .584f);
            Vector3 point = Vector3.Lerp(start, toward, help);
            point.x += .021f * Mathf.Sin(work * Mathf.PI * 2);
            string key = "BandageRoll";
            var spin = Quaternion.Euler(9 - work * 34, 3, 5 + work * 15);

            if (Item == Item.Medkit)
            {
                key = "MedicineVial";
            }
            else if (Item == Item.Dressing)
            {
                key = "DressingRoll";
            }
            else if (Item == Item.Tablets)
            {
                key = "Blister";
                spin *= Quaternion.Euler(-55, 0, 0);
            }

            Prop = Set(key, point, spin);
            Pinch(point + Vector3.right * .024f, Quaternion.Euler(12, -25, -10 - 26 * work));
        }
    }
}
