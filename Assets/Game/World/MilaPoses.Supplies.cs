using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        private readonly string[] _eat = { "StewOpen", "StewScoop", "StewEat" };
        private readonly string[] _milk = { "MilkOpen", "MilkRaise", "MilkTaste" };
        private readonly string[] _water = { "Uncap", "Raise", "Swallow" };
        private readonly string[] _dose = { "CheckPills", "Dispense", "Dose" };
        private readonly string[] _gauze = { "Wrap1", "Wrap2", "Wrap3" };
        private readonly string[] _medicine = { "AidKit1", "AidKit2", "AidKit3" };
        private readonly string[] _help = { "PrepareAid", "OfferAid", "Bind" };

        public void TakeMeal(ItemUse use, Vector3 direction)
        {
            if (Parcel.IsExchanging && Parcel.Act.CanFinish(use))
            {
                EatFromHand(use);
                return;
            }

            if (Craft.CanDrink(use))
            {
                DrinkAfterFiltering(use);
                return;
            }

            Begin(MilaMotion.Meal, _ink.Pivot.position + direction);
            float phase = use.Phase;
            float lift = Ramp(phase, .06f, .338f) * (1 - Ramp(phase, .766f, .957f));
            float sip = Ramp(phase, .408f, .573f) * (1 - Ramp(phase, .675f, .81f));
            var stance = new Vector4(.004f + .009f * lift - .008f * sip, -.005f - .009f * lift + .011f * sip,
                .003f + .004f * lift - .007f * sip, 2);
            int index = SelectStep(phase, .254f, .507f);
            if (phase >= .816f)
            {
                index = 1;
            }

            string[] poses = _eat;
            if (use.Item == Item.Water)
            {
                poses = _water;
            }
            else if (use.Item == Item.Milk || use.Item == Item.SweetDrink)
            {
                poses = _milk;
            }

            bool isCup = use.Item == Item.Broth || use.Item == Item.SweetDrink;
            string pose = poses[index];
            Draw(pose, stance, 1, pose == "Raise", isCup);
        }

        public void TreatSelf(ItemUse use, Vector3 direction, float opening)
        {
            Begin(MilaMotion.Treat, _ink.Pivot.position + direction);
            float phase = use.Phase;
            float lift = Ramp(phase, .039f, .332f) * (1 - Ramp(phase, .718f, .98f));
            float pain = Ramp(phase, .642f, .736f) * (1 - Ramp(phase, .746f, .823f));
            var stance = new Vector4(.004f + lift * .011f - .006f * pain,
                -.009f - .006f * lift + .007f * pain, .002f + .004f * lift, 2);
            int index = SelectStep(phase, .263f, .526f);
            string[] poses = _gauze;
            if (use.Item == Item.Tablets)
            {
                poses = _dose;
            }
            else if (use.Item == Item.Medkit)
            {
                poses = _medicine;
                if (phase > .858f)
                {
                    index = 1;
                }
            }

            Draw(poses[index], stance);
            _ink.React(Mood.Exhausted, opening, phase * 2.22f, pain > .71f);
        }

        public void Treat(PlayerAssist player, ItemUse use, bool isPatient, float step, float mouth)
        {
            BeginPair(MilaMotion.Bandage, player.Care, player);
            float lift = Ramp(use.Phase, .025f, .29f) * (1 - Ramp(use.Phase, .781f, .969f));
            Vector4 stance = GetReach(step, lift);
            Vector3 wrist;
            Vector3 elbow;
            if (isPatient)
            {
                Draw("Wrap1", stance);
                wrist = _ink.GetPaintPoint(174, 274, .062f);
                elbow = _ink.GetPaintPoint(144, 220, .062f);
            }
            else
            {
                int index = SelectStep(use.Phase, .21f, .434f);
                if (use.Item == Item.Tablets)
                {
                    Draw("Give", stance);
                    wrist = _ink.GetPaintPoint(74, 206, .168f);
                }
                else
                {
                    float height = 1 - index * .057f;
                    Draw(_help[index], stance, height);
                    wrist = GetPatientPoint(index);
                }

                elbow = _observer.position;
            }

            player.Care.Show(use, isPatient, wrist, elbow);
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

        private int SelectStep(float phase, float lift, float apply)
        {
            if (phase >= apply)
            {
                return 2;
            }

            if (phase >= lift)
            {
                return 1;
            }

            return 0;
        }

        private Vector3 GetPatientPoint(int step)
        {
            switch (step)
            {
                case 0:
                    return _ink.GetPaintPoint(116, 241, .198f);

                case 1:
                    return _ink.GetPaintPoint(123, 273, .191f);

                default:
                    return _ink.GetPaintPoint(164, 276, .154f);
            }
        }
    }
}
