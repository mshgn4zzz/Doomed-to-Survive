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
            string pose = "Idle";
            if (isListening)
            {
                pose = "ListenClose";
            }
            else if (isPlanning)
            {
                pose = "Hi";
            }
            else
            {
                switch (mood)
                {
                    case Mood.Grateful:
                        pose = "Speak";
                        if (utterance > .904f)
                        {
                            pose = "EaseUp";
                        }

                        break;

                    case Mood.Amused:
                        pose = "Smile";
                        break;

                    case Mood.Relieved:
                        pose = "EaseUp";
                        if (utterance > .904f)
                        {
                            pose = "Smile";
                        }

                        break;

                    case Mood.Offended:
                        pose = "CrossArms";
                        break;

                    case Mood.Worried:
                        pose = "Troubled";
                        break;

                    case Mood.Exhausted:
                        pose = "Blink";
                        break;
                }
            }

            _ink.ShowDirection(_ink.Views.Standing, _frame.forward, _observer.position, expression: pose,
                isRelief: IsRelief, stance: new Vector4(0, 0, 0, 2));
        }

        public void MakeBed(Vector3 direction, float phase)
        {
            Begin(MilaMotion.Rest, _ink.Pivot.position + direction);
            var stance = new Vector4(0, 0, 0, 3);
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

        public void Share(Handover gift)
        {
            Begin(MilaMotion.Handover, _observer.position, Parcel);
            string pose = Parcel.Act.GetDrawing(gift);
            Draw(pose, new Vector4(0, 0, 0, 2));
            if (_ink.Current == pose || Parcel.IsExchanging)
            {
                Parcel.Exchange(gift);
            }
        }

        public void PrepareMeal(PlayerAssist player, SharedMeal meal, float mouth)
        {
            BeginPair(MilaMotion.Cook, player.Cooking, player);
            string pose = "OfferBoth";
            if (meal.Phase > .18f && meal.Phase < .83f)
            {
                pose = "CountLoad";
            }
            else if (meal.IsMade)
            {
                pose = "BigThanks";
            }

            Draw(pose, new Vector4(0, 0, 0, 2));
            if (_ink.Current != pose && player.Cooking.IsVisible == false)
            {
                return;
            }

            Vector3 first = _ink.GetPalm(-.067f, .547f, .163f);
            Vector3 second = _ink.GetPalm(.067f, .547f, .163f);
            player.Cooking.Show(meal, first, second);
            _ink.React(Mood.Listening, mouth, meal.Elapsed);
        }

        public void Improvise(FieldCraft craft, float opening)
        {
            Begin(MilaMotion.Craft, _observer.position, Craft);
            float phase = craft.Phase;
            string pose = "SortSmall";
            if (craft.Plan.Result == Item.Water)
            {
                pose = "PourReady";
                if (phase > .13f && phase < .879f)
                {
                    pose = "PourTilt";
                    if (phase > .28f && phase < .77f)
                    {
                        pose = "PourWatch";
                    }
                }
            }
            else if (craft.Plan.Result == Item.Filter)
            {
                pose = "AcceptSmall";
                if (phase > .19f && phase < .824f)
                {
                    pose = "WeighSmall";
                }
            }
            else if (craft.Plan.Result == Item.Bandage || craft.Plan.Result == Item.Dressing)
            {
                pose = "PrepareAid";
                if (phase >= .267f && phase <= .857f)
                {
                    pose = "OfferAid";
                    if (phase > .43f)
                    {
                        pose = "Bind";
                    }
                }
            }
            else if (phase >= .237f && phase < .816f)
            {
                pose = "PickSmall";
            }

            Draw(pose, new Vector4(0, 0, 0, 2));
            if (_ink.Current == pose)
            {
                Craft.Show(craft, _ink);
            }

            _ink.React(Mood.Listening, opening, craft.Elapsed);
        }
    }
}
