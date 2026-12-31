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
            bool isCup = use.Item == Item.Broth || use.Item == Item.SweetDrink;
            if (Parcel.IsExchanging && use.IsReceived || isCup)
            {
                Begin(MilaMotion.Meal, _observer.position, Parcel);
                string bite = Parcel.Act.GetBite(use);
                Draw(bite, new Vector4(0, 0, 0, 2));
                if (_ink.Current == bite || Parcel.IsVisible)
                {
                    Parcel.ContinueMeal(use);
                }

                return;
            }

            Begin(MilaMotion.Meal, _ink.Pivot.position + direction);
            float phase = use.Phase;
            var stance = new Vector4(0, 0, 0, 2);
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
            else if (use.Item == Item.Milk)
            {
                poses = _milk;
            }

            string pose = poses[index];
            Draw(pose, stance, 1, pose == "Swallow");
        }

        public void TreatSelf(ItemUse use, Vector3 direction, float opening)
        {
            Begin(MilaMotion.Treat, _ink.Pivot.position + direction);
            float phase = use.Phase;
            var stance = new Vector4(0, 0, 0, 2);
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
            _ink.React(Mood.Exhausted, opening, phase * 2.22f);
        }

        public void Treat(PlayerAssist player, ItemUse use, bool isPatient, float mouth)
        {
            BeginPair(MilaMotion.Bandage, player.Care, player);
            var stance = new Vector4(0, 0, 0, 2);
            Vector3 wrist;
            Vector3 elbow;
            if (isPatient)
            {
                Draw("Wrap1", stance);
                if (_ink.Current != "Wrap1")
                {
                    return;
                }

                wrist = _ink.GetPaintPoint(174, 274, .062f);
                elbow = _ink.GetPaintPoint(144, 220, .062f);
            }
            else
            {
                int index = SelectStep(use.Phase, .21f, .434f);
                if (use.Item == Item.Tablets)
                {
                    Draw("Give", stance);
                    if (_ink.Current != "Give")
                    {
                        return;
                    }

                    wrist = _ink.GetPaintPoint(74, 206, .168f);
                }
                else
                {
                    float height = 1 - index * .014f;
                    Draw(_help[index], stance, height);
                    int displayed = System.Array.IndexOf(_help, _ink.Current);
                    if (displayed < 0)
                    {
                        return;
                    }

                    wrist = GetPatientPoint(displayed);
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
