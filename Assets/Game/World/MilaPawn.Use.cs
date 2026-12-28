using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        private readonly string[] _eat = { "StewOpen", "StewScoop", "StewEat" };
        private readonly string[] _milk = { "MilkOpen", "MilkRaise", "MilkTaste" };
        private readonly string[] _water = { "Uncap", "Raise", "Swallow" };
        private readonly string[] _dose = { "CheckPills", "Dispense", "Dose" };
        private readonly string[] _gauze = { "Wrap1", "Wrap2", "Wrap3" };
        private readonly string[] _medicine = { "AidKit1", "AidKit2", "AidKit3" };
        private readonly string[] _help = { "PrepareAid", "OfferAid", "Bind" };
        private readonly string[] _giveDose = { "CheckPills", "Dispense", "Give" };
        private readonly string[] _offerKit = { "AidKit1", "AidKit2", "Bind" };
        private readonly string[] _camp = { "KneelRoll", "Unroll", "Camp" };
        private readonly float[] _restHeights = { .69f, .66f, .47f };
        private readonly float[] _supportHeights = { 1, .95f, .87f };

        public void Share(Handover gift, float mouth)
        {
            _restFacing = Vector3.zero;
            IsCrouching = false;
            Actor.SetHeight(1.75f);
            Arms.Share(gift, mouth);
        }

        public void ShowUse(ItemUse use, bool isPatient = false)
        {
            float phase = use.Phase;

            int step = 0;

            if (phase >= .52f)
            {
                step = 2;
            }
            else if (phase >= .265f)
            {
                step = 1;
            }

            string[] poses = SelectPoses(use, isPatient);
            float height = 1;

            if (poses == _camp)
            {
                height = _restHeights[step];
            }
            else if (poses == _help || poses == _offerKit && step == 2)
            {
                height = _supportHeights[step];
            }
            else if (phase >= .81f && poses != _gauze && poses != _dose)
            {
                step = 1;
            }

            string frame = poses[step];
            bool isFlipped = frame == "Raise";
            IsCrouching = height < .8f;
            Actor.SetHeight(1.75f * height);
            bool isCup = use.Item == Item.Broth || use.Item == Item.SweetDrink;
            Actor.Ink.Show(frame, isFlipped, height, isCup);
        }

        private string[] SelectPoses(ItemUse use, bool isPatient)
        {
            if (use.IsHelping && isPatient == false)
            {
                if (use.Item == Item.Tablets)
                {
                    return _giveDose;
                }

                if (use.Item == Item.Medkit)
                {
                    return _offerKit;
                }

                return _help;
            }

            switch (use.Item)
            {
                case Item.Water:
                    return _water;

                case Item.SweetDrink:
                case Item.Milk:
                    return _milk;

                case Item.Tablets:
                    return _dose;

                case Item.Medkit:
                    return _medicine;

                case Item.Dressing:
                case Item.Bandage:
                    return _gauze;

                case Item.Bedroll:
                    return _camp;

                default:
                    return _eat;
            }
        }
    }
}
