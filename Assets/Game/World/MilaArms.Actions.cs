using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        public void MakeBed(Vector3 direction, float phase, float room)
        {
            float down = Ramp(phase, .205f, .644f);
            float reach = Ramp(phase, .39f, .671f) * (1 - Ramp(phase, .726f, .952f));
            float push = .05f + .11f * down + reach * .037f;
            float bend = -.026f - .097f * down - .029f * reach;
            SetStance(_frame.parent.position + direction, true, push, bend, .083f * down, -1, true);
            ShowActivity(Bedding);
            Bedding.Place(_base, phase, room);
            _ink.React(Mood.Exhausted, 0, phase, phase > .72f && phase < .804f);
        }

        public void TakeSupply(SupplyPoint point, float phase, bool isLow)
        {
            ShowActivity(Pickup);
            Pickup.Prepare(point);
            Vector3 delta = Pickup.Target - _frame.parent.position;
            Vector3 ahead = Vector3.ProjectOnPlane(delta, Vector3.up);
            float distance = ahead.magnitude;
            float lean = Ramp(phase, 0, .471f) * (1 - Ramp(phase, .57f, .941f));
            float length = .019f + Mathf.Clamp(.052f + (distance - .59f) * .278f, .043f, .244f) * lean;
            float lift = Mathf.Clamp((delta.y - 1.247f) * .642f, -.176f, .069f);
            float tilt = .048f;
            float overhang = Mathf.Max(0, distance - .783f);

            if (isLow)
            {
                lift = Mathf.Clamp(delta.y - .47f, -.132f, .042f);
                length = .018f + Mathf.Clamp(distance - .504f, .044f, .182f) * lean;
                tilt = .047f;
                overhang = Mathf.Max(0, distance - .732f);
            }
            else if (delta.y > 1.476f)
            {
                tilt = -.034f;
                overhang += Mathf.InverseLerp(1.476f, 1.704f, delta.y) * .071f;
            }

            if (point.Station == Station.Weapon)
            {
                overhang = Mathf.Max(0, distance - .621f);
                length = .027f + .117f * lean;
            }

            float advance = Mathf.Min(.431f, overhang) * Ramp(phase, 0, .361f) * (1 - Ramp(phase, .659f, 1));
            _ink.SetFootOffset(ahead.normalized * advance);
            SetStance(Pickup.Target, isLow, length, lift * lean, tilt * lean, -1, true);
            Pickup.PickUp(_base, phase, isLow);
            float blink = Ramp(phase, .132f, .224f) * (1 - Ramp(phase, .238f, .307f));
            _ink.React(Mood.Listening, 0, phase, blink > .578f);
        }

        public void Converse(Vector3 target, Mood mood, float elapsed, float utterance, bool isListening,
            bool isPlanning)
        {
            Gestures.Play(mood, elapsed, utterance, isListening, isPlanning);
            Vector3 body = Gestures.Body;
            SetStance(target, false, body.x, body.y, body.z, -1, true);
            ShowActivity(Gestures);
            Gestures.Place(_base);
        }

        public void Share(Handover gift, float mouth, float step)
        {
            float lift = Ramp(gift.Phase, .048f, .525f);
            float release = Ramp(gift.Phase, .642f, .97f);
            float reach = lift * (1 - release);
            SetStance(_observer.position, false, .017f + reach * .092f, -.013f - .034f * reach,
                .025f + .029f * reach, step, true);
            ShowActivity(Parcel);
            Parcel.Show(gift, _base, lift, release);
            Mood mood = Mood.Grateful;
            if (gift.IsFromMila)
            {
                mood = Mood.Relieved;
            }

            _ink.React(mood, mouth, gift.Phase * .67f);
        }

        public void PrepareMeal(SharedMeal meal, float mouth, float step)
        {
            float phase = meal.Phase;
            float lift = Ramp(phase, 0, .205f) * (1 - Ramp(phase, .804f, .987f));
            float inspect = Ramp(phase, .135f, .506f) * (1 - Ramp(phase, .611f, .83f));
            float height = Mathf.Max(0, _frame.position.y + 1.495f - _observer.position.y);
            float crouch = Mathf.Min(.164f, height * .37f) * lift;
            SetStance(_observer.position, false, .021f + .076f * lift, -.033f - .035f * inspect - crouch,
                .037f + .056f * inspect, step, true);
            ShowActivity(Cooking);
            Cooking.Show(meal, _base);
            Mood mood = Mood.Listening;
            if (meal.IsMade)
            {
                mood = Mood.Grateful;
            }

            _ink.React(mood, mouth, phase * 3.42f, phase > .67f && phase < .698f);
        }

        public void TreatSelf(ItemUse use, Vector3 direction, float opening)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, .039f, .332f) * (1 - Ramp(phase, .718f, .98f));
            float pain = Ramp(phase, .642f, .736f) * (1 - Ramp(phase, .746f, .823f));
            float take = 0;
            if (use.Item == Item.Tablets)
            {
                take = Ramp(phase, .519f, .616f) * (1 - Ramp(phase, .673f, .825f));
            }

            float tuck = .018f + .038f * lift - .029f * take;
            float lean = .022f + lift * .054f - .026f * pain;
            SetStance(_frame.position + direction, false, lean, -.03f - .018f * lift + .024f * pain,
                tuck, -1, true);
            ShowActivity(Care);
            Vector3 lips = _base + new Vector3(.003f, .166f - .49f * tuck, .118f + tuck);
            Care.DressWound(use, _base, lips);
            Mood expression = Mood.Exhausted;
            if (phase > .815f)
            {
                expression = Mood.Relieved;
            }

            bool isBlinking = pain > .71f || take > .843f;
            float mouth = Mathf.Max(opening, Mathf.Max(take * .52f, pain * .41f));
            _ink.React(expression, mouth, phase * 2.22f, isBlinking);
        }

        public void Improvise(FieldCraft craft, Vector3 direction, float opening)
        {
            float phase = craft.Phase;
            float lift = Ramp(phase, 0, .296f) * (1 - Ramp(phase, .794f, 1));
            SetStance(_frame.parent.position + direction, false, .017f + lift * .053f,
                -.022f - lift * .029f, .027f * lift, -1, true);
            ShowActivity(Craft);
            Craft.Show(craft, _base);
            Mood expression = Mood.Listening;
            if (craft.IsMade)
            {
                expression = Mood.Relieved;
            }

            _ink.React(expression, opening, phase * 2.163f, phase > .735f && phase < .781f);
        }

        public void TakeMeal(ItemUse use, Vector3 direction)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, .124f, .37f) * (1 - Ramp(phase, .766f, .957f));
            float sip = Ramp(phase, .408f, .573f) * (1 - Ramp(phase, .675f, .81f));
            float tuck = .018f + .037f * lift - .049f * sip;
            float lean = .016f + lift * .059f - .04f * sip;
            SetStance(_frame.position + direction, false, lean, -.013f - .024f * lift + .023f * sip,
                tuck, -1, true);
            ShowActivity(Parcel);

            float height = .147f;
            if (use.Item == Item.Stew || use.Item == Item.Broth)
            {
                height = .156f;
            }

            Vector3 lips = _base + new Vector3(.003f, height - .49f * tuck, .118f + tuck);
            Parcel.TakeMeal(use, _base, lips);
            float open = Ramp(phase, .457f, .535f) * (1 - Ramp(phase, .598f, .661f));
            bool isBlinking = phase > .573f && phase < .685f;
            _ink.React(Mood.Listening, .555f * open, phase * 1.94f, isBlinking);
        }

        public void Treat(ItemUse use, bool isPatient, float step, float mouth)
        {
            float lift = Ramp(use.Phase, .025f, .29f) * (1 - Ramp(use.Phase, .781f, .969f));
            float pull = Ramp(use.Phase, .545f, .646f) * (1 - Ramp(use.Phase, .686f, .79f));
            SetStance(_observer.position, false, .013f + lift * .082f - pull * .021f,
                -.015f - .043f * lift, .008f + .016f * lift, step, true);
            ShowActivity(Care);
            Care.Show(use, isPatient, _base);
            Mood mood = Mood.Worried;
            if (isPatient)
            {
                mood = Mood.Exhausted;
            }

            if (use.IsApplied)
            {
                mood = Mood.Relieved;
            }

            _ink.React(mood, mouth, use.Phase * 2.8f);
        }

        public void Lift(bool isLiftingPlayer, float phase, float mouth)
        {
            float reach = Ramp(phase, .03f, .29f);
            float pull = Ramp(phase, .38f, .89f);
            float release = Ramp(phase, .886f, 1);
            float strain = Mathf.Sin(phase * 28) * .006f;
            float push = .029f + .085f * reach - .078f * pull;
            float bend = -.049f * reach + .078f * pull + strain;
            if (isLiftingPlayer == false)
            {
                push = .035f + .079f * pull;
                bend = -.102f + .134f * pull + strain;
            }

            SetStance(_observer.position, true, push, bend, .019f * reach, -1, true);
            ShowActivity(Rescue);
            Rescue.Show(isLiftingPlayer, _base, phase, reach, pull, release);
            Mood mood = Mood.Exhausted;
            if (isLiftingPlayer)
            {
                mood = Mood.Worried;
            }

            _ink.React(mood, Mathf.Max(mouth, Mathf.Max(0, strain) * 55), phase * 2.45f);
        }
    }
}
