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
        private readonly MilaCare _care = new MilaCare();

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
            if (Craft.CanBind(use))
            {
                DressAfterCrafting(use, opening);
                return;
            }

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
            float crouch = Mathf.Clamp(_frame.position.y + 1.5f - _observer.position.y, 0, .68f);
            Vector4 stance = GetReach(step, lift);
            stance.x *= .486f;
            stance.z *= .32f;
            stance.y -= .02f * crouch;
            Draw("Idle", stance);
            Vector3 eye = _hands.Align(_care, _observer);
            if (isPatient && use.Item == Item.Tablets)
            {
                Transform stage = _hands.Stage;
                Vector3 lips = stage.InverseTransformPoint(_ink.GetPaintPoint(149.5f, 182.3f, 0, true));
                Vector3 hand = _care.TakeTablet(use, crouch, eye, lips);
                _hands.Place(use.Elapsed);
                player.Care.GiveTablet(use, stage, hand, _care.Left.Contact);
            }
            else if (isPatient)
            {
                _care.OfferArm(use, crouch);
                _hands.Place(use.Elapsed);
                player.Care.Apply(use, _hands.LeftWrist, _hands.LeftElbow);
            }
            else
            {
                _care.Assist(player.Care, use, _hands.Stage, crouch);
                _hands.Place(use.Elapsed);
            }

            _ink.ShowGesture(_care, mouth, use.Elapsed);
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
    }
}
