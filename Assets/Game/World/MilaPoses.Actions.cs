using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void Converse(Vector3 target, Mood mood, float elapsed, float utterance, bool isListening,
            bool isPlanning)
        {
            Begin(MilaMotion.Listen, target);
            float weight = Mathf.Sin(elapsed * 2.19f) * .002f;
            float nod = Ramp(utterance, .02f, .18f) * (1 - Ramp(utterance, .183f, .4f));
            var stance = new Vector4(.012f + weight, -.004f - .005f * nod, .009f * nod, 2);
            string pose = "Idle";
            if (isListening)
            {
                stance.x += .009f;
            }
            else if (isPlanning)
            {
                pose = "Hi";
            }
            else if (mood == Mood.Amused || mood == Mood.Offended || mood == Mood.Relieved)
            {
                pose = "Smile";
            }
            else if (mood == Mood.Exhausted)
            {
                stance.y -= .018f;
                stance.z += .026f;
            }

            _ink.ShowDirection(_ink.Views.Standing, _frame.forward, _observer.position, expression: pose,
                isRelief: IsRelief, stance: stance);
        }

        public void MakeBed(Vector3 direction, float phase)
        {
            Begin(MilaMotion.Rest, _ink.Pivot.position + direction);
            float down = Ramp(phase, .205f, .644f);
            var stance = new Vector4(.019f + .035f * down, -.018f * down, .021f * down, 3);
            if (phase < .413f)
            {
                Draw("KneelRoll", stance, .696f, IsFacingLeft());
                return;
            }

            Draw("Unroll", stance, .662f, IsFacingLeft());
        }

        public void Sleep(Vector3 direction, bool isFlipped)
        {
            Begin(MilaMotion.Rest, _ink.Pivot.position + direction);
            Draw("Camp", new Vector4(0, 0, 0, 3), .453f, isFlipped);
        }

        public void Share(Handover gift, float mouth, float step)
        {
            Begin(MilaMotion.Handover, _observer.position, Parcel);
            float lift = Ramp(gift.Phase, .048f, .525f);
            float release = Ramp(gift.Phase, .642f, .97f);
            float reach = lift * (1 - release);
            Vector4 stance = GetReach(step, reach);
            stance.x *= .48f;
            stance.z *= .32f;
            if (gift.IsBundle && gift.IsFromMila == false)
            {
                float catchLoad = Ramp(gift.Reaction, 0, .13f) * (1 - Ramp(gift.Reaction, .19f, .334f));
                float hug = Ramp(gift.Reaction, .291f, .451f) * (1 - Ramp(gift.Reaction, .68f, .869f));
                stance.y -= .009f * catchLoad;
                stance.x += .018f * catchLoad - .012f * hug;
                stance.z += .021f * catchLoad;
            }

            Draw("Idle", stance);
            Parcel.Exchange(gift, _observer);
            _ink.ShowGesture(Parcel.Act, mouth, gift.Progress * 2.86f);
        }

        private void EatFromHand(ItemUse use)
        {
            Begin(MilaMotion.Meal, _observer.position, Parcel);
            float raise = Ramp(use.Phase, .119f, .456f) * (1 - Ramp(use.Phase, .686f, .899f));
            var posture = new Vector4(.006f - .008f * raise, -.021f + .012f * raise, .005f - .013f * raise, 2);
            Draw("Idle", posture);
            Vector3 mouth = _ink.GetPaintPoint(149.5f, 182.3f, 0, true);
            Parcel.ContinueMeal(use, _observer, mouth);
            _ink.ShowGesture(Parcel.Act, 0, 2.86f + use.Elapsed);
        }

        public void PrepareMeal(PlayerAssist player, SharedMeal meal, float mouth, float step)
        {
            BeginPair(MilaMotion.Cook, player.Cooking, player);
            float phase = meal.Phase;
            float lift = Ramp(phase, 0, .205f) * (1 - Ramp(phase, .804f, .987f));
            Vector4 stance = GetReach(step, lift);
            float crouch = Mathf.Clamp(_frame.position.y + 1.5f - _observer.position.y, 0, .68f);
            stance.x *= .486f;
            stance.z *= .32f;
            stance.y -= .02f * crouch;
            Draw("Idle", stance);
            _hands.Align(_cups, _observer);
            _cups.Hold(player.Cooking, meal, _hands.Stage, lift, crouch);
            _hands.Place(meal.Elapsed);
            _ink.ShowGesture(_cups, mouth, meal.Elapsed);
        }

        public void Improvise(FieldCraft craft, Vector3 direction, float opening)
        {
            bool isTool = craft.Plan.Result == Item.Water || craft.Plan.Result == Item.Filter;
            Vector3 gaze = _ink.Pivot.position + direction;
            if (isTool)
            {
                gaze = _observer.position;
            }

            Begin(MilaMotion.Craft, gaze, Craft);
            float phase = craft.Phase;
            float lift = Ramp(phase, 0, .296f) * (1 - Ramp(phase, .794f, 1));
            if (isTool)
            {
                var toolStance = new Vector4(.016f + lift * .027f, -.012f - lift * .013f, .014f * lift, 2);
                Draw("Idle", toolStance);
                _hands.Align(Craft, _observer);
                Craft.Show(craft, _hands.Stage);
                _hands.Place(craft.Elapsed);
                _ink.ShowGesture(Craft, opening, craft.Elapsed);
                return;
            }

            _hands.Hide();
            var stance = new Vector4(.005f + .009f * lift, -.006f - .008f * lift, .005f * lift, 2);
            if (phase < .274f || phase >= .752f)
            {
                Draw("PrepareAid", stance);
            }
            else if (phase < .481f)
            {
                Draw("OfferAid", stance, .949f);
            }
            else
            {
                Draw("Bind", stance, .888f);
            }

            Craft.Show(craft, _hands.Stage);
            _ink.React(Mood.Listening, opening, phase * 2.163f, phase > .735f && phase < .781f);
        }

        private void DrinkAfterFiltering(ItemUse use)
        {
            Begin(MilaMotion.Meal, _observer.position, Craft);
            float lift = Ramp(use.Phase, .125f, .445f) * (1 - Ramp(use.Phase, .686f, .897f));
            var posture = new Vector4(.016f - .019f * lift, -.012f + .007f * lift, -.015f * lift, 2);
            Draw("Idle", posture);
            Vector3 eye = _hands.Align(Craft, _observer);
            Vector3 mouth = _ink.GetPaintPoint(149.5f, 182.3f, 0, true);
            Craft.Drink(use, _hands.Stage, eye, mouth);
            float time = Craft.Seconds + use.Elapsed;
            _hands.Place(time);
            _ink.ShowGesture(Craft, 0, time);
        }

        public void Lift(PlayerAssist player, bool isLiftingPlayer, float phase, float mouth)
        {
            BeginPair(MilaMotion.Rescue, player.Rescue, player);
            float reach = Ramp(phase, .03f, .29f);
            float pull = Ramp(phase, .38f, .89f);
            float release = Ramp(phase, .886f, 1);
            float strain = Mathf.Sin(phase * 28) * .006f;
            float push = .027f + .052f * reach - .045f * pull;
            float rise = -.051f * reach + .117f * pull + strain;
            Mood mood = Mood.Worried;
            if (isLiftingPlayer == false)
            {
                push = .025f + .061f * pull;
                rise = -.068f + .128f * pull + strain;
                mood = Mood.Exhausted;
            }

            Draw("Care", new Vector4(push, rise, .016f * reach, 3), .685f + .094f * pull);
            Vector3 palm = _ink.GetPaintPoint(81, 318, .118f);
            player.Rescue.Show(palm, reach, pull, release);
            _ink.React(mood, Mathf.Max(mouth, Mathf.Max(0, strain) * 55), phase * 2.45f);
        }

        private Vector4 GetReach(float step, float reach)
        {
            float sway = 0;
            if (step >= 0)
            {
                sway = .006f * Mathf.Cos(step * Mathf.PI);
            }

            return new Vector4(.013f + reach * .057f, -.021f + sway + .007f * reach, .015f + .013f * reach, 2);
        }
    }
}
